using UnityEngine;

namespace Rimshot
{
    public sealed class DrumStick : MonoBehaviour
    {
        [SerializeField] private TrackedPose controller;
        [SerializeField] private Transform tip;
        [SerializeField] private DrumPad[] pads;
        [SerializeField, Min(0.01f)] private float minimumNormalSpeed = 0.8f;
        [SerializeField, Range(0f, 1f)] private float minimumDirection = 0.5f;
        [SerializeField, Min(0.01f)] private float maximumSampleGap = 0.1f;
        [SerializeField, Min(0.01f)] private float maximumSampleDistance = 0.5f;

        public DrumHand Hand => controller == null ? DrumHand.None : controller.TrackingSource switch
        {
            TrackedPose.Source.LeftHand => DrumHand.Left,
            TrackedPose.Source.RightHand => DrumHand.Right,
            _ => DrumHand.None
        };

        private Vector3 previousTip;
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
                return;

            var velocity = displacement / dt;
            DrumPad first = null;
            var earliest = float.PositiveInfinity;
            foreach (var pad in pads)
            {
                if (pad != null && pad.TryCrossing(from, currentTip, velocity,
                        minimumNormalSpeed, minimumDirection, out var fraction) && fraction < earliest)
                {
                    first = pad;
                    earliest = fraction;
                }
            }

            if (first != null)
            {
                // 같은 스윙의 공간 교차 비율로 DSP 타격 시각도 보간한다.
                var hitDspTime = currentDspTime - System.Math.Max(0d, currentDspTime - fromDspTime) * (1d - earliest);
                first.TryPlayHit(velocity.magnitude, this, hitDspTime, Vector3.LerpUnclamped(from, currentTip, earliest));
            }
        }
    }
}
