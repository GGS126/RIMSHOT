using UnityEngine;

namespace Rimshot
{
    public sealed class DrumStick : MonoBehaviour
    {
        [SerializeField] private TrackedPose controller;
        [SerializeField] private Transform tip;
        [SerializeField] private DrumPad[] pads;
        [SerializeField, Min(0.005f)] private float rearmHeight = 0.015f;
        [SerializeField, Range(0f, 1f)] private float minimumDirection = 0.5f;
        [SerializeField, Min(0.01f)] private float maximumSampleGap = 0.1f;
        [SerializeField, Min(0.01f)] private float maximumSampleDistance = 0.5f;

        public Vector3 TipPosition => tip != null ? tip.position : transform.position;
        public DrumHand Hand => controller == null ? DrumHand.None : controller.TrackingSource switch
        {
            TrackedPose.Source.LeftHand => DrumHand.Left,
            TrackedPose.Source.RightHand => DrumHand.Right,
            _ => DrumHand.None
        };

        [SerializeField] private Transform impactVisual;
        [SerializeField] private BossBattle battle;
        private Vector3 visualRest;
        private float impactAge;
        private float impactStrength;

        private readonly System.Collections.Generic.HashSet<DrumPad> blockedPads = new();
        private readonly Vector3[] motionSteps = new Vector3[64];
        private readonly double[] motionTimes = new double[64];
        private int motionHead, motionCount;
        public float LastSwingDistance { get; private set; }
        public bool LastMotionValid { get; private set; }
        private void ClearMotion() { motionCount = motionHead = 0; LastMotionValid = false; LastSwingDistance = 0f; }
        private void RecordMotion(Vector3 step, double now)
        {
            motionSteps[motionHead] = step; motionTimes[motionHead] = now;
            motionHead = (motionHead + 1) % 64; motionCount = Mathf.Min(64, motionCount + 1);
        }
        private void CaptureMotion(Vector3 normal, double now, float fraction)
        {
            var net = Vector3.zero; int count = 0; double oldest = now;
            for (int i = 0; i < motionCount; i++)
            {
                int at = (motionHead - 1 - i + 64) % 64;
                if (now - motionTimes[at] > .20d) break;
                net += motionSteps[at] * (i == 0 ? fraction : 1f); oldest = motionTimes[at]; count++;
            }
            LastSwingDistance = Mathf.Clamp(-Vector3.Dot(net, normal), 0f, 1f);
            LastMotionValid = count >= 2 && now - oldest >= .025d;
        }
        private Vector3 previousTip;
        private Vector3? previousVelocity;
        private double previousTipDspTime;
        private bool hasPreviousTip;
        private Vector3[] padPositions;
        private Vector3[] padNormals;
        private bool padPoseValid;
        private double previousSampleTime;

        private void Awake()
        {
            if (impactVisual != null) visualRest = impactVisual.localPosition;
            padPositions = new Vector3[pads?.Length ?? 0];
            padNormals = new Vector3[padPositions.Length];
        }

        private void OnEnable()
        {
            if (battle != null) battle.Restarted += ResetStrikeState;
        }

        private void OnDisable()
        {
            if (battle != null) battle.Restarted -= ResetStrikeState;
            ResetStrikeState();
        }

        internal void ShowImpact(float strength)
        {
            if (impactVisual == null || strength <= 0f) return;
            impactStrength = Mathf.Max(impactStrength, strength);
            impactAge = 0f;
            impactVisual.localPosition = visualRest - Vector3.forward * (.0015f + .004f * impactStrength);
        }

        private void ResetImpact()
        {
            impactStrength = 0f;
            if (impactVisual != null) impactVisual.localPosition = visualRest;
        }

        private void UpdateImpact()
        {
            if (impactStrength <= 0f || StageMenuPanels.PerformancePaused) return;
            impactAge += Time.unscaledDeltaTime;
            if (impactAge >= .09f)
            {
                ResetImpact();
                return;
            }
            impactVisual.localPosition = visualRest - Vector3.forward * (.0015f + .004f * impactStrength) *
                (1f - Mathf.SmoothStep(0f, 1f, impactAge / .09f));
        }
        private void OnApplicationPause(bool paused) => ResetStrikeState();

        private void ResetStrikeState()
        {
            hasPreviousTip = false;
            ClearMotion();
            padPoseValid = false;
            previousVelocity = null;
            blockedPads.Clear();
            ResetImpact();
        }

        private void LateUpdate()
        {
            UpdateImpact();
            if (StageMenuPanels.PerformancePaused || (StageMenuPanels.IsCalibrating && !StageMenuPanels.IsTestingDrums) ||
                controller == null || !controller.IsTracked || tip == null)
            {
                hasPreviousTip = false;
            ClearMotion();
                return;
            }

            var currentTip = tip.position;
            var currentDspTime = AudioSettings.dspTime;
            var from = previousTip;
            var fromDspTime = previousTipDspTime;
            previousTipDspTime = currentDspTime;
            previousTip = currentTip;
            var hadPreviousTip = hasPreviousTip;
            hasPreviousTip = true;

            // 추적이 돌아온 첫 프레임이나 위치가 크게 튄 프레임은 타격으로 처리하지 않는다.
            var sampleTime = Time.unscaledTimeAsDouble;
            var dt = (float)(sampleTime - previousSampleTime);
            previousSampleTime = sampleTime;
            var displacement = currentTip - from;
            var travelLimit = Mathf.Min(maximumSampleDistance, .035f + 22f * dt);
            var moved = UpdatePadPoses();
            if (!hadPreviousTip || dt <= 0 || dt > maximumSampleGap || pads == null || moved ||
                displacement.sqrMagnitude > travelLimit * travelLimit)
            {
                previousVelocity = null;
                ClearMotion();
                blockedPads.Clear();
                if (pads != null)
                    foreach (var pad in pads)
                        if (pad != null && pad.HeightAboveSurface(currentTip) < pad.RearmDistance(rearmHeight))
                            blockedPads.Add(pad);
                return;
            }

            RecordMotion(displacement, sampleTime);
            var velocity = displacement / dt;
            var prior = previousVelocity ?? velocity;
            previousVelocity = velocity;
            TryStrikeSegment(from, currentTip, velocity, prior, fromDspTime, currentDspTime, dt);
        }

        private bool UpdatePadPoses()
        {
            if (pads == null) return false;
            var moved = false;
            for (var i = 0; i < pads.Length; i++)
            {
                if (pads[i] == null) continue;
                var surface = pads[i].transform;
                var position = surface.position;
                var normal = surface.up;
                moved |= padPoseValid && ((position - padPositions[i]).sqrMagnitude > .000001f ||
                    (normal - padNormals[i]).sqrMagnitude > .000001f);
                padPositions[i] = position;
                padNormals[i] = normal;
            }
            padPoseValid = true;
            return moved;
        }

        private bool TryStrikeSegment(Vector3 from, Vector3 to, Vector3 velocity, Vector3 prior,
            double fromDsp, double toDsp, float deltaTime)
        {
            DrumPad first = null;
            var earliest = float.PositiveInfinity;
            foreach (var pad in pads)
            {
                if (pad == null) continue;
                if (blockedPads.Contains(pad))
                {
                    if (Mathf.Max(pad.HeightAboveSurface(from), pad.HeightAboveSurface(to)) < pad.RearmDistance(rearmHeight))
                        continue;
                    blockedPads.Remove(pad);
                }
                if (pad.TryCrossing(from, to, velocity, pad.MinimumStrikeSpeed, pad.DirectionThreshold(minimumDirection),
                        out var fraction) && fraction < earliest)
                {
                    first = pad;
                    earliest = fraction;
                }
            }

            if (first == null)
            {
#if UNITY_EDITOR
                StrikeDiagnostics.Rejected(Hand, pads, from, to, velocity, rearmHeight, minimumDirection);
#endif
                return false;
            }
            blockedPads.Add(first);
            var hitDspTime = toDsp - System.Math.Max(0d, toDsp - fromDsp) * (1d - earliest);
            var normal = first.transform.up;
            var previousDown = Mathf.Clamp(-Vector3.Dot(prior, normal), 0f, 8f);
            var currentDown = Mathf.Clamp(-Vector3.Dot(velocity, normal), 0f, 8f);
            // Limit the previous sample's influence after a rebound or a tracking spike.
            previousDown = Mathf.Clamp(previousDown, currentDown * .62f, currentDown * 1.38f);
            var historyWeight = .33f * Mathf.Exp(-deltaTime / .025f);
            var speed = Mathf.Lerp(currentDown, previousDown, historyWeight);
            CaptureMotion(normal, Time.unscaledTimeAsDouble, earliest);
            bool accepted = first.TryPlayHit(speed, this, hitDspTime, Vector3.LerpUnclamped(from, to, earliest));
            ClearMotion();
            return accepted;
        }
    }
}
