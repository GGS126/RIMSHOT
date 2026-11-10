using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    public sealed class DrumKitHeight : MonoBehaviour
    {
        private const string Preference = "Rimshot.DrumKitHeight";
        private const float MaximumOffset = 0.30f;
        private const float DeadZone = 0.35f;
        private InputAction axis;
        private float originalHeight;
        private float offset;
        private bool dirty;

        private void Awake()
        {
            originalHeight = transform.localPosition.y;
            var saved = PlayerPrefs.GetFloat(Preference);
            SetHeight(float.IsNaN(saved) || float.IsInfinity(saved) ? 0f : saved);
        }

        private void OnEnable()
        {
            axis = new InputAction(type: InputActionType.Value, binding: "<XRController>{LeftHand}/thumbstick/y");
            axis.Enable();
        }

        private void Update()
        {
            var direction = axis.ReadValue<float>();
            if (StageMenuPanels.PerformancePaused || !Application.isFocused || Mathf.Abs(direction) < DeadZone)
            {
                SaveHeight();
                return;
            }

            var old = offset;
            SetHeight(offset + direction * 0.24f * Time.unscaledDeltaTime);
            dirty |= old != offset;
        }

        private void SetHeight(float value)
        {
            offset = Mathf.Clamp(value, -MaximumOffset, MaximumOffset);
            var position = transform.localPosition;
            position.y = originalHeight + offset;
            transform.localPosition = position;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveHeight();
        }

        private void OnDisable()
        {
            SaveHeight();
            axis?.Dispose();
        }

        private void SaveHeight()
        {
            if (!dirty) return;
            PlayerPrefs.SetFloat(Preference, offset);
            PlayerPrefs.Save();
            dirty = false;
        }
    }
}
