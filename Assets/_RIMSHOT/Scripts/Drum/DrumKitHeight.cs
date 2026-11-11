using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    // All offsets are relative to the authored kit and instrument poses.
    public sealed class DrumKitHeight : MonoBehaviour
    {
        internal enum Preset { Default, Seated, Standing, Custom }

        [Serializable]
        private struct PadPose
        {
            public DrumType instrument;
            public Vector3 offset;
            public Vector2 tilt;
        }

        [Serializable]
        private sealed class Layout
        {
            public int version = 1;
            public Preset preset;
            public Vector3 offset;
            public float yaw;
            public PadPose[] pads;
        }

        private const string Preference = "Rimshot.DrumLayout.v1";
        private const string LegacyHeight = "Rimshot.DrumKitHeight";
        private static readonly Vector3 KitLimit = new(.35f, .36f, .28f);
        private static readonly Vector3 PadLimit = new(.30f, .28f, .30f);
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private DrumPad[] pads;
        private Vector3[] restPositions;
        private Quaternion[] restRotations;
        private Layout layout;
        private InputAction axis;
        private bool dirty;

        internal DrumPad[] Pads => pads;
        internal Preset CurrentPreset => layout.preset;

        private void Awake()
        {
            originalPosition = transform.localPosition;
            originalRotation = transform.localRotation;
            pads = GetComponentsInChildren<DrumPad>(true);
            restPositions = new Vector3[pads.Length];
            restRotations = new Quaternion[pads.Length];
            for (var i = 0; i < pads.Length; i++)
            {
                restPositions[i] = pads[i].transform.localPosition;
                restRotations[i] = pads[i].transform.localRotation;
            }
            Load();
        }

        private void OnEnable()
        {
            if (StageMenuPanels.IsCalibrating || StageMenuPanels.CalibrationRequested) return;
            axis = new InputAction(type: InputActionType.Value, binding: "<XRController>{LeftHand}/thumbstick/y");
            axis.Enable();
        }

        private void Update()
        {
            if (axis == null || StageMenuPanels.IsCalibrating) return;
            var direction = axis.ReadValue<float>();
            if (StageMenuPanels.PerformancePaused || !Application.isFocused || Mathf.Abs(direction) < .35f)
            {
                SaveIfDirty();
                return;
            }

            if (Move(-1, transform.position + Vector3.up * (direction * .24f * Time.unscaledDeltaTime)))
                dirty = true;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveIfDirty();
        }

        private void OnDisable()
        {
            SaveIfDirty();
            axis?.Dispose();
            axis = null;
        }

        private void SaveIfDirty()
        {
            if (dirty) Save();
        }

        internal void Save()
        {
            PlayerPrefs.SetString(Preference, JsonUtility.ToJson(layout));
            PlayerPrefs.Save();
            dirty = false;
        }

        internal void Load()
        {
            var initial = CreateLayout();
            layout = initial;
            if (!PlayerPrefs.HasKey(Preference))
            {
                var height = Finite(PlayerPrefs.GetFloat(LegacyHeight));
                initial.offset.y = Mathf.Clamp(height, -.30f, .30f);
                if (initial.offset.y != 0f) initial.preset = Preset.Custom;
            }
            else
            {
                try
                {
                    var saved = JsonUtility.FromJson<Layout>(PlayerPrefs.GetString(Preference));
                    if (saved != null && saved.version == 1 && saved.pads != null)
                    {
                        initial.offset = Clamp(saved.offset, KitLimit);
                        initial.yaw = Mathf.Clamp(Finite(saved.yaw), -35f, 35f);
                        initial.preset = Enum.IsDefined(typeof(Preset), saved.preset) ? saved.preset : Preset.Custom;
                        foreach (var entry in saved.pads)
                        {
                            var index = Array.FindIndex(pads, pad => pad.Instrument == entry.instrument);
                            if (index < 0) continue;
                            initial.pads[index].offset = Clamp(entry.offset, PadLimit);
                            initial.pads[index].tilt = LimitTilt(entry.tilt);
                        }
                    }
                }
                catch (ArgumentException)
                {
                    layout = CreateLayout();
                }
            }
            Apply();
            if (!WithinRange())
            {
                layout = CreateLayout();
                Apply();
            }
        }

        private Layout CreateLayout()
        {
            var result = new Layout { pads = new PadPose[pads.Length] };
            for (var i = 0; i < pads.Length; i++) result.pads[i].instrument = pads[i].Instrument;
            return result;
        }

        internal void SetPreset(Preset preset)
        {
            layout = CreateLayout();
            layout.preset = preset;
            layout.offset = preset switch
            {
                Preset.Seated => new Vector3(0f, -.25f, -.09f),
                Preset.Standing => new Vector3(0f, .14f, .08f),
                _ => Vector3.zero
            };
            Apply();
        }

        internal bool ResetKit() => SetKit(Vector3.zero, 0f);

        internal bool ResetPad(int index) => SetPad(index, Vector3.zero, Vector2.zero);

        internal string CaptureLayout() => JsonUtility.ToJson(layout);

        internal void RestoreDraft(string draft)
        {
            layout = JsonUtility.FromJson<Layout>(draft);
            Apply();
        }

        internal bool Move(int index, Vector3 worldPosition)
        {
            if (index >= 0)
            {
                var parent = pads[index].transform.parent;
                return SetPad(index, parent.InverseTransformPoint(worldPosition) - restPositions[index], layout.pads[index].tilt);
            }
            var localPosition = transform.parent == null ? worldPosition : transform.parent.InverseTransformPoint(worldPosition);
            return SetKit(localPosition - originalPosition, layout.yaw);
        }

        internal bool Rotate(int index, Vector2 degrees)
        {
            return index < 0 ? SetKit(layout.offset, layout.yaw + degrees.x) :
                SetPad(index, layout.pads[index].offset, layout.pads[index].tilt + degrees);
        }

        private bool SetKit(Vector3 offset, float yaw)
        {
            offset = Clamp(offset, KitLimit);
            yaw = Mathf.Clamp(Finite(yaw), -35f, 35f);
            var oldOffset = layout.offset;
            var oldYaw = layout.yaw;
            if (offset == oldOffset && yaw == oldYaw) return false;
            layout.offset = offset;
            layout.yaw = yaw;
            ApplyKit();
            if (WithinRange())
            {
                layout.preset = Preset.Custom;
                return true;
            }
            layout.offset = oldOffset;
            layout.yaw = oldYaw;
            ApplyKit();
            return false;
        }

        private bool SetPad(int index, Vector3 offset, Vector2 tilt)
        {
            offset = Clamp(offset, PadLimit);
            tilt = LimitTilt(tilt);
            var previous = layout.pads[index];
            if (offset == previous.offset && tilt == previous.tilt) return false;
            layout.pads[index].offset = offset;
            layout.pads[index].tilt = tilt;
            ApplyPad(index);
            if (WithinRange())
            {
                layout.preset = Preset.Custom;
                return true;
            }
            layout.pads[index] = previous;
            ApplyPad(index);
            return false;
        }

        private void Apply()
        {
            ApplyKit();
            for (var i = 0; i < pads.Length; i++) ApplyPad(i);
        }

        private void ApplyKit() => transform.SetLocalPositionAndRotation(originalPosition + layout.offset,
            originalRotation * Quaternion.Euler(0f, layout.yaw, 0f));

        private void ApplyPad(int i)
        {
            var pose = layout.pads[i];
            pads[i].transform.SetLocalPositionAndRotation(restPositions[i] + pose.offset,
                restRotations[i] * Quaternion.Euler(pose.tilt.y, 0f, -pose.tilt.x));
        }

        private bool WithinRange()
        {
            foreach (var pad in pads)
            {
                var point = pad.transform.position;
                if (point.y < .43f || point.y > 1.90f || point.z < .23f || point.z > 1.45f || Mathf.Abs(point.x) > 1.22f)
                    return false;
            }
            return true;
        }

        internal bool HasOverlap()
        {
            for (var i = 0; i < pads.Length; i++)
                for (var j = i + 1; j < pads.Length; j++)
                {
                    var delta = pads[i].transform.position - pads[j].transform.position;
                    var spacing = (pads[i].SurfaceRadius + pads[j].SurfaceRadius) * .85f;
                    if (Mathf.Abs(delta.y) < .13f && delta.x * delta.x + delta.z * delta.z < spacing * spacing)
                        return true;
                }
            return false;
        }

        private static Vector2 LimitTilt(Vector2 tilt) =>
            Vector2.ClampMagnitude(new Vector2(Finite(tilt.x), Finite(tilt.y)), 35f);

        private static Vector3 Clamp(Vector3 value, Vector3 limit) => new(
            Mathf.Clamp(Finite(value.x), -limit.x, limit.x),
            Mathf.Clamp(Finite(value.y), -limit.y, limit.y),
            Mathf.Clamp(Finite(value.z), -limit.z, limit.z));

        private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
    }
}
