using System;
using System.Text;
using UnityEngine;

namespace Rimshot
{
    public sealed class QteFeedback : MonoBehaviour
    {
        [SerializeField] private QteSequence sequence;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private UnityEngine.UI.Text patternText;
        [SerializeField] private UnityEngine.UI.Text timerText;
        [SerializeField] private AudioSource successAudio;
        [SerializeField] private AudioClip successClip;

        private readonly StringBuilder patternLabel = new StringBuilder(128);
        private int lastTenth = -1;
        private bool resultVisible;
        private float resultSeconds;

        private void OnEnable()
        {
            if (sequence == null)
                return;
            sequence.ProgressChanged += Refresh;
            sequence.Result += ShowResult;
            Refresh();
        }

        private void OnDisable()
        {
            if (sequence == null)
                return;
            sequence.ProgressChanged -= Refresh;
            sequence.Result -= ShowResult;
        }

        private void Update()
        {
            if (sequence == null)
                return;

            if (sequence.IsActive)
            {
                var tenth = Mathf.CeilToInt(sequence.RemainingSeconds * 10f);
                if (timerText != null && tenth != lastTenth)
                {
                    lastTenth = tenth;
                    timerText.text = $"{tenth / 10f:0.0}s LEFT";
                }
            }
            else if (resultVisible)
            {
                resultSeconds -= Time.deltaTime;
                if (resultSeconds <= 0f)
                {
                    resultVisible = false;
                    SetVisible(false);
                }
            }
        }

        private void Refresh()
        {
            resultVisible = false;
            SetVisible(sequence.IsActive);
            if (!sequence.IsActive || patternText == null)
                return;

            patternLabel.Clear();
            for (var i = 0; i < sequence.Pattern.Count; i++)
            {
                if (i > 0) patternLabel.Append(" > ");
                var type = sequence.Pattern[i];
                var current = i == sequence.Progress;
                var tint = i < sequence.Progress ? "8592A3" : ColorUtility.ToHtmlStringRGB(DrumPresentation.ColorFor(type));
                patternLabel.Append("<color=#").Append(tint).Append('>');
                if (current) patternLabel.Append("<b>[");
                patternLabel.Append(DrumPresentation.Label(type));
                if (current) patternLabel.Append("]</b>");
                patternLabel.Append("</color>");
            }
            patternText.text = patternLabel.ToString();
            if (timerText != null)
            {
                timerText.color = Color.white;
                timerText.text = $"{sequence.RemainingSeconds:0.0}s LEFT";
            }
            lastTenth = -1;
        }

        private void ShowResult(bool success)
        {
            resultVisible = true;
            resultSeconds = 1.6f;
            SetVisible(true);
            if (patternText != null)
                patternText.text = success ? "<color=#71F2BE>SUCCESS</color>" : "<color=#FF727D>FAILED</color>";
            if (timerText != null)
                timerText.text = success ? "ATTACK BLOCKED" : "ATTACK LANDED";
            if (success && successAudio != null && successClip != null)
                successAudio.PlayOneShot(successClip);
        }

        private void SetVisible(bool visible)
        {
            if (panel != null) panel.alpha = visible ? 1f : 0f;
        }
    }
}
