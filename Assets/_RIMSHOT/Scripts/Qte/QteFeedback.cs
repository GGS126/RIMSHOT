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

        [SerializeField] private MusicManager music;
        [SerializeField] private RectTransform timeFill;
        private int lastBeat = -1;
        private readonly StringBuilder patternLabel = new StringBuilder(128);
        private int lastTenth = -1;
        private bool resultVisible;
        private float resultSeconds;
        private float hudOpacity = 1f;

        internal void ConfigureRhythmHud()
        {
            transform.position = new Vector3(0f, 1.36f, 1.88f);
            transform.localScale = Vector3.one * .00155f;
            if (GetComponent<Canvas>() is { } canvas) canvas.sortingOrder = 3;
            if (patternText != null)
            {
                patternText.resizeTextForBestFit = true;
                patternText.resizeTextMinSize = 18;
                patternText.resizeTextMaxSize = 28;
            }
        }

        internal void SetHudOpacity(float opacity)
        {
            hudOpacity = opacity;
            SetVisible(sequence.IsActive || sequence.HasPreview || resultVisible);
        }

        private void OnEnable()
        {
            if (sequence == null)
                return;
            var font = StageMenuPanels.MenuFont;
            if (font != null)
            {
                if (patternText != null) patternText.font = font;
                if (timerText != null) timerText.font = font;
            }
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
            if (sequence == null || StageMenuPanels.PerformancePaused)
                return;

            if (sequence.Authored is { } authored)
            {
                UpdateAuthored(authored);
                return;
            }

            if (sequence.IsActive)
            {
                var tenth = Mathf.CeilToInt(sequence.RemainingSeconds * 10f);
                var beatLength = music != null && music.Song != null ? music.BeatLength : 0.5d;
                var beats = Mathf.CeilToInt((float)(sequence.RemainingSeconds / beatLength));
                SetTimeFill(sequence.RemainingSeconds / sequence.TotalSeconds);
                if (timerText != null && (tenth != lastTenth || beats != lastBeat))
                {
                    lastTenth = tenth;
                    lastBeat = beats;
                    timerText.text = $"{sequence.Progress + 1}/{sequence.Pattern.Count}   ·   {tenth / 10f:0.0}초   ·   {beats}박";
                }
            }
            else if (resultVisible)
            {
                if (sequence.CanAcceptInput) resultSeconds -= Time.deltaTime;
                if (resultSeconds <= 0f)
                {
                    resultVisible = false;
                    SetVisible(false);
                }
            }
        }

        private void UpdateAuthored(SongChallenge cue)
        {
            if (music == null || timerText == null) return;
            var remaining = sequence.HasPreview ? (float)music.AttackWarningRemaining : sequence.RemainingSeconds;
            var tenth = Mathf.CeilToInt(remaining * 10f);
            SetTimeFill(sequence.IsActive && cue.Kind == SongChallengeKind.ChargeBlock
                ? (float)sequence.Progress / sequence.RequiredRollHits
                : remaining / (sequence.HasPreview ? 3f : sequence.TotalAuthoredSeconds));
            if (tenth == lastTenth) return;
            lastTenth = tenth;
            if (sequence.HasPreview)
                timerText.text = $"{tenth / 10f:0.0}초 후 시작";
            else if (cue.Kind == SongChallengeKind.ChargeBlock)
                timerText.text = $"{sequence.Progress}/{sequence.RequiredRollHits}  ·  {tenth / 10f:0.0}초";
            else if (cue.Notes != null && cue.Notes.Length > 0)
            {
                var next = cue.Notes[Mathf.Min(sequence.Progress, cue.Notes.Length - 1)];
                var until = sequence.CueTime(next.Beat) - music.Position;
                timerText.text = until > .15d ? $"타격까지 {until:0.0}초" : "지금!";
            }
        }

        private void Refresh()
        {
            resultVisible = false;
            SetVisible(sequence.IsActive || sequence.HasPreview);
            if (sequence.Authored is { } cue && patternText != null)
            {
                patternLabel.Clear();
                if (cue.Kind == SongChallengeKind.ChargeBlock)
                    patternLabel.Append(DrumPresentation.Label(cue.RollInstrument)).Append(" 연타");
                else if (cue.Kind == SongChallengeKind.DualCrash)
                    patternLabel.Append("왼쪽 + 오른쪽 크래시 동시 타격");
                else if (cue.Notes != null)
                    for (var i = 0; i < cue.Notes.Length; i++)
                    {
                        if (i > 0) patternLabel.Append(" > ");
                        var selected = sequence.IsActive && i == sequence.Progress;
                        if (selected) patternLabel.Append("<b>[");
                        patternLabel.Append(DrumPresentation.Label(cue.Notes[i].Instrument));
                        if (selected) patternLabel.Append("]</b>");
                    }
                patternText.text = patternLabel.ToString();
                lastTenth = -1;
                UpdateAuthored(cue);
                return;
            }
            SetTimeFill(sequence.IsActive ? sequence.RemainingSeconds / sequence.TotalSeconds : 0f);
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
                if (current) patternLabel.Append("<b><size=36>[");
                patternLabel.Append(DrumPresentation.Label(type));
                if (current) patternLabel.Append("]</size></b>");
                patternLabel.Append("</color>");
            }
            patternText.text = patternLabel.ToString();
            if (timerText != null)
            {
                timerText.color = Color.white;
                timerText.text = $"{sequence.Progress + 1}/{sequence.Pattern.Count}   ·   {sequence.RemainingSeconds:0.0}초";
            }
            lastTenth = lastBeat = -1;
        }

        private void ShowResult(bool success)
        {
            resultVisible = true;
            resultSeconds = 1.6f;
            SetVisible(true);
            if (patternText != null)
                patternText.text = success ? "<color=#71F2BE>반격 성공</color>" : "<color=#FF727D>방어 실패</color>";
            if (timerText != null)
                timerText.text = success ? "공격을 막았습니다" : "공격을 받았습니다";
            if (success && successAudio != null && successClip != null)
                successAudio.PlayOneShot(successClip, 0.82f * PlayerSettings.Get(PlayerSettings.Option.Sfx));
        }

        private void SetTimeFill(float fraction)
        {
            if (timeFill != null)
                timeFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        private void SetVisible(bool visible)
        {
            if (panel != null) panel.alpha = visible ? hudOpacity : 0f;
        }
    }
}
