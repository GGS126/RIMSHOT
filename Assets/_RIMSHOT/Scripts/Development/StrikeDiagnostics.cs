#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace Rimshot
{
    internal static class StrikeDiagnostics
    {
        private static bool enabled;
        private static double nextRejection;

        [MenuItem("RIMSHOT/Strike Diagnostics")]
        private static void Toggle()
        {
            enabled = !enabled;
            Menu.SetChecked("RIMSHOT/Strike Diagnostics", enabled);
        }

        internal static void Accepted(DrumType type, DrumHand hand, double dsp, float speed, float strength, bool queued)
        {
            if (!enabled) return;
            var request = queued ? AudioSettings.dspTime.ToString("F4") : "none";
            Debug.Log($"Strike {hand}/{type}: accepted, contact DSP {dsp:F4}, normal {speed:F2} m/s, strength {strength:F2}, audio request DSP {request}");
        }

        internal static void HapticRequested(DrumHit hit)
        {
            if (enabled) Debug.Log($"Strike {hit.Hand}/{hit.Instrument} at {hit.DspTime:F4}: haptic requested");
        }

        internal static void Rejected(DrumHand hand, DrumPad[] pads, Vector3 from, Vector3 to, Vector3 velocity,
            float rearmHeight, float minDirection)
        {
            var now = Time.unscaledTimeAsDouble;
            if (!enabled || now < nextRejection) return;
            foreach (var pad in pads)
            {
                if (pad == null || pad.Instrument == DrumType.Kick || pad.HeightAboveSurface(from) <= 0f ||
                    pad.HeightAboveSurface(to) > 0f ||
                    (pad.transform.position - to).sqrMagnitude > 2f * pad.SurfaceRadius * pad.SurfaceRadius) continue;
                var normal = -Vector3.Dot(velocity, pad.transform.up);
                var reason = normal < pad.MinimumStrikeSpeed ? "below speed threshold" :
                    normal < velocity.magnitude * pad.DirectionThreshold(minDirection) ? "glancing direction" :
                    pad.HeightAboveSurface(from) < pad.RearmDistance(rearmHeight) ? "inside rearm band or outside rim" :
                    "outside rim";
                Debug.Log($"Strike {hand}/{pad.Instrument}: rejected ({reason}), sample DSP {AudioSettings.dspTime:F4}, normal {normal:F2} m/s");
                nextRejection = now + .15d;
                return;
            }
        }
    }
}
#endif
