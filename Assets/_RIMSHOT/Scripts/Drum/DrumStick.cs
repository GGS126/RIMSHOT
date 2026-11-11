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

        public DrumHand Hand => controller == null ? DrumHand.None : controller.TrackingSource switch
        {
            TrackedPose.Source.LeftHand => DrumHand.Left,
            TrackedPose.Source.RightHand => DrumHand.Right,
            _ => DrumHand.None
        };

        private readonly System.Collections.Generic.HashSet<DrumPad> blockedPads = new();
        private Vector3 previousTip;
        private Vector3? previousVelocity;
        private double previousTipDspTime;
        private bool hasPreviousTip;

        private void OnDisable() => hasPreviousTip = false;
        private void OnApplicationPause(bool paused) => hasPreviousTip = false;

        private void LateUpdate()
        {
            if (controller == null || !controller.IsTracked || tip == null)
            {
                hasPreviousTip = false;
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
            var dt = Time.unscaledDeltaTime;
            var displacement = currentTip - from;
            if (!hadPreviousTip || dt <= 0 || dt > maximumSampleGap || pads == null ||
                displacement.sqrMagnitude > maximumSampleDistance * maximumSampleDistance)
            {
                previousVelocity = null;
                blockedPads.Clear();
                if (pads != null)
                    foreach (var pad in pads)
                        if (pad != null && pad.HeightAboveSurface(currentTip) < rearmHeight)
                            blockedPads.Add(pad);
                return;
            }

            var velocity = displacement / dt;
            var prior = previousVelocity ?? velocity;
            previousVelocity = velocity;
            TryStrikeSegment(from, currentTip, velocity, prior, fromDspTime, currentDspTime, dt);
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
                    if (Mathf.Max(pad.HeightAboveSurface(from), pad.HeightAboveSurface(to)) < rearmHeight)
                        continue;
                    blockedPads.Remove(pad);
                }
                if (pad.TryCrossing(from, to, velocity, pad.MinimumStrikeSpeed, minimumDirection,
                        out var fraction) && fraction < earliest)
                {
                    first = pad;
                    earliest = fraction;
                }
            }

            if (first == null) return false;
            blockedPads.Add(first);
            var hitDspTime = toDsp - System.Math.Max(0d, toDsp - fromDsp) * (1d - earliest);
            var normal = first.transform.up;
            var previousDown = Mathf.Clamp(-Vector3.Dot(prior, normal), 0f, 8f);
            var currentDown = Mathf.Clamp(-Vector3.Dot(velocity, normal), 0f, 8f);
            var historyWeight = 0.48f * Mathf.Exp(-deltaTime / 0.025f);
            var speed = Mathf.Lerp(currentDown, previousDown, historyWeight);
            return first.TryPlayHit(speed, this, hitDspTime, Vector3.LerpUnclamped(from, to, earliest));
        }
    }
}
