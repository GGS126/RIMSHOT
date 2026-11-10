using System;
using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed class RhythmFeedback : MonoBehaviour
    {
        [SerializeField] private RhythmManager rhythm;
        [SerializeField] private Text judgmentText;
        [SerializeField] private Text beatText;
        [SerializeField] private Image beatPulse;
        [SerializeField] private bool showBeatGuide = true;
        [SerializeField, Min(0.1f)] private float displaySeconds = 0.65f;

        private double hideAt;
        private float lastBpm = -1;

        private void OnEnable()
        {
            if (judgmentText != null)
                judgmentText.enabled = false;
            if (rhythm != null)
                rhythm.Judged += Show;
        }

        private void OnDisable()
        {
            if (rhythm != null)
                rhythm.Judged -= Show;
        }

        private void Update()
        {
            if (judgmentText != null && judgmentText.enabled && Time.unscaledTimeAsDouble >= hideAt)
                judgmentText.enabled = false;

            if (beatText != null)
                beatText.enabled = showBeatGuide;
            if (beatPulse != null)
                beatPulse.enabled = showBeatGuide;
            if (!showBeatGuide || rhythm == null)
                return;

            if (beatText != null && rhythm.Bpm != lastBpm)
            {
                lastBpm = rhythm.Bpm;
                beatText.text = $"{lastBpm:0.#} BPM";
            }

            if (beatPulse != null)
            {
                var beat = rhythm.GetBeatPosition(AudioSettings.dspTime);
                var phase = (float)(beat - Math.Floor(beat));
                var color = beatPulse.color;
                color.a = rhythm.BeatGuideRunning ? Mathf.Lerp(1f, 0.18f, Mathf.Clamp01(phase / 0.32f)) : 0.18f;
                beatPulse.color = color;
            }
        }

        private void Show(RhythmJudgment result)
        {
            if (rhythm.UsesPerformanceRules) return;
            if (judgmentText == null)
                return;

            (judgmentText.text, judgmentText.color) = result.Grade switch
            {
                RhythmGrade.Perfect => ("PERFECT", new Color(0.45f, 1f, 0.77f)),
                RhythmGrade.Good => ("GOOD", new Color(1f, 0.84f, 0.38f)),
                _ => ("MISS", new Color(1f, 0.49f, 0.49f))
            };
            judgmentText.enabled = true;
            hideAt = Time.unscaledTimeAsDouble + displaySeconds;
        }
}
}
