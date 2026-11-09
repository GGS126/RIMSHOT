using UnityEngine;

namespace Rimshot
{
    public sealed class FlowFeedback : MonoBehaviour
    {
        [SerializeField] private FlowManager flow;
        [SerializeField] private UnityEngine.UI.Image fill;
        [SerializeField] private UnityEngine.UI.Text valueText;
        [SerializeField] private UnityEngine.UI.Text idleText;

        private static readonly Color Low = new Color(0.95f, 0.48f, 0.34f);
        private static readonly Color High = new Color(0.35f, 0.91f, 0.77f);
        private static readonly Color Idle = new Color(1f, 0.68f, 0.3f);
        private int lastValue = -1;
        private int lastFillStep = -1;

        private void OnEnable()
        {
            if (flow == null)
                return;

            flow.ValueChanged += ShowValue;
            flow.DecayChanged += ShowDecay;
            ShowDecay(flow.IsDecaying);
        }

        private void OnDisable()
        {
            if (flow == null)
                return;
            flow.ValueChanged -= ShowValue;
            flow.DecayChanged -= ShowDecay;
        }

        private void ShowValue(float value)
        {
            var rounded = Mathf.RoundToInt(value);
            if (valueText != null && rounded != lastValue)
            {
                valueText.text = $"FLOW  {rounded}";
                lastValue = rounded;
            }

            // 0.5% 단위로 갱신해 자연 감소 중 불필요한 UI 재빌드를 줄인다.
            var fillStep = Mathf.RoundToInt(flow.Normalized * 200f);
            if (fill == null || fillStep == lastFillStep)
                return;

            fill.fillAmount = fillStep / 200f;
            lastFillStep = fillStep;
            UpdateColor(flow.IsDecaying);
        }

        private void ShowDecay(bool decaying)
        {
            if (idleText != null)
                idleText.enabled = decaying;
            ShowValue(flow.Current);
            UpdateColor(decaying);
        }

        private void UpdateColor(bool decaying)
        {
            if (fill != null)
                fill.color = decaying ? Idle : Color.Lerp(Low, High, flow.Normalized);
        }
    }
}
