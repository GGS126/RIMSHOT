using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.OpenXR.Input;

namespace Rimshot
{
    public enum DrumHand { None, Left, Right }

    public sealed class DrumHaptics : MonoBehaviour
    {
        [SerializeField] private DrumPad[] pads;
        [SerializeField] private QteSequence qte;
        private InputAction left;
        private InputAction right;
        private Coroutine counterPulse;
        private double nextLeftPulse;
        private double nextRightPulse;

        private void OnEnable()
        {
            nextLeftPulse = nextRightPulse = 0d;
            left = Bind("LeftHand");
            right = Bind("RightHand");
            if (pads != null)
                foreach (var pad in pads)
                    if (pad != null) pad.Hit += OnHit;
            if (qte != null) qte.Result += OnQte;
        }

        private void OnDisable()
        {
            if (pads != null)
                foreach (var pad in pads)
                    if (pad != null) pad.Hit -= OnHit;
            if (qte != null) qte.Result -= OnQte;
            if (counterPulse != null)
                StopCoroutine(counterPulse);
            counterPulse = null;
            left?.Dispose();
            right?.Dispose();
        }

        private static InputAction Bind(string hand)
        {
            var action = new InputAction(binding: "<XRController>{" + hand + "}/haptic", expectedControlType: "Haptic");
            action.Enable();
            return action;
        }

        private static bool Send(InputAction action, float strength, float duration)
        {
            if (!Application.isFocused || action == null || !action.enabled || action.controls.Count == 0)
                return false;
            strength *= PlayerSettings.Get(PlayerSettings.Option.Haptics);
            if (strength <= 0f) return false;
            OpenXRInput.SendHapticImpulse(action, strength, duration);
            return true;
        }

        private void OnHit(DrumHit hit)
        {
            if (hit.Hand == DrumHand.None) return;
            var isLeft = hit.Hand == DrumHand.Left;
            var now = Time.unscaledTimeAsDouble;
            if (now < (isLeft ? nextLeftPulse : nextRightPulse)) return;
            var action = isLeft ? left : right;
            var force = hit.Strength;
            var (amplitude, duration) = StrikePulse(hit.Instrument, force);
            if (!Send(action, amplitude, duration)) return;
#if UNITY_EDITOR
            StrikeDiagnostics.HapticRequested(hit);
#endif
            var nextPulse = now + Mathf.Max(.018f, duration);
            if (isLeft) nextLeftPulse = nextPulse;
            else nextRightPulse = nextPulse;
        }

        internal static (float amplitude, float duration) StrikePulse(DrumType instrument, float strength)
        {
            var force = Mathf.Clamp01(strength);
            var (weight, duration) = instrument switch
            {
                DrumType.HiHat => (.60f, .015f),
                DrumType.Crash or DrumType.LeftCrash => (Mathf.Lerp(.74f, 1.18f, force), .022f),
                DrumType.Kick => (1.12f, .027f),
                DrumType.Snare => (1f, .017f),
                _ => (.87f, .028f)
            };
            return (Mathf.Min(.52f, Mathf.Lerp(.075f, .44f, force) * weight),
                Mathf.Lerp(.009f, duration, force));
        }

        private void OnQte(bool success)
        {
            if (!success || (left.controls.Count == 0 && right.controls.Count == 0))
                return;
            if (counterPulse != null)
                StopCoroutine(counterPulse);
            counterPulse = StartCoroutine(PlayCounter());
        }

        private IEnumerator PlayCounter()
        {
            // 마지막 드럼 타격의 진동 뒤에 반격 패턴을 재생한다.
            yield return null;
            Send(left, 0.36f, 0.045f);
            Send(right, 0.36f, 0.045f);
            yield return new WaitForSecondsRealtime(0.075f);
            Send(left, 0.50f, 0.05f);
            Send(right, 0.50f, 0.05f);
            counterPulse = null;
        }
    }
}
