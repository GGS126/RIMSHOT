using System.Linq;
using UnityEngine;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        [SerializeField] private SongData[] songs;
        [SerializeField] private StageScore score;
        private static SongData selectedSong;
        private static bool openSelectorOnLoad;
        private static string lastPlayedRecordId;
        private SongData[] catalog;
        private int songIndex;
        private RectTransform selectionPanel;
        private UnityEngine.UI.Text selectionTitle;
        private UnityEngine.UI.Text selectionDetails;
        private UnityEngine.UI.Text selectionRecord;
        private UnityEngine.UI.Text venueCaption;
        private RectTransform scoreHud;
        private UnityEngine.UI.Text pointsLabel;
        private UnityEngine.UI.Text targetLabel;
        private UnityEngine.UI.Text chartFeedback;
        private UnityEngine.UI.Text modeLabel;
        private UnityEngine.UI.Image timingTrack;
        private UnityEngine.UI.Image timingFill;
        private DrumPad[] chartPads;
        private RectTransform resultPanel;
        private UnityEngine.UI.Text resultTitle;
        private UnityEngine.UI.Text resultStats;
        private Canvas[] stageCanvases;
        private float nextHudRefresh;

        public void ShowSongSelection()
        {
            openSelectorOnLoad = false;
            if (selectionPanel == null) CreateSongSelection();
            home.SetActive(false);
            selectionPanel.gameObject.SetActive(true);
            RefreshSongSelection();
        }

        private void CreateSongSelection()
        {
            catalog = (songs ?? System.Array.Empty<SongData>())
                .Where(s => s != null && s.Clip != null && s.Duration > 0).Distinct().ToArray();
#if UNITY_EDITOR
            var combatTest = UnityEditor.AssetDatabase.LoadAssetAtPath<SongData>(
                "Assets/_RIMSHOT/Audio/Music/Combat Playtest.asset");
            if (combatTest != null && combatTest.Clip != null && !catalog.Contains(combatTest))
                catalog = catalog.Append(combatTest).ToArray();
#endif
            foreach (var rhythmSong in Resources.LoadAll<SongData>("Music").OrderBy(s => s.Title))
                if (rhythmSong != null && rhythmSong.Clip != null && rhythmSong.Duration > 0 && !catalog.Contains(rhythmSong))
                    catalog = catalog.Append(rhythmSong).ToArray();
            var previousIndex = System.Array.FindIndex(catalog, song => song.RecordId == lastPlayedRecordId);
            songIndex = previousIndex >= 0 ? previousIndex : Mathf.Max(0, System.Array.FindIndex(catalog, s => s.RhythmOnly));
            selectionPanel = NewPanel("Song Selection", 850, 595, new Vector3(0, 1.55f, 2.30f), 4);
            Label(selectionPanel, "곡 선택", 0, 212, 750, 58, 43);
            selectionTitle = Label(selectionPanel, "", 0, 122, 720, 70, 42);
            selectionDetails = Label(selectionPanel, "", 0, 51, 750, 50, 28);
            selectionRecord = Label(selectionPanel, "", 0, -18, 740, 74, 27);
            if (catalog.Length > 1)
            {
                MakeButton(selectionPanel, "<", -340, 122, 74, () => ChangeSong(-1));
                MakeButton(selectionPanel, ">", 340, 122, 74, () => ChangeSong(1));
            }
            if (catalog.Length > 0)
                MakeButton(selectionPanel, "이 곡으로 시작", 0, -139, 440, StartSelectedSong);
            venueCaption=MakeButton(selectionPanel,"",0,-77,600,ToggleVenue,38).GetComponentInChildren<UnityEngine.UI.Text>();
            MakeButton(selectionPanel, "뒤로", 0, -225, 330, () =>
            {
                selectionPanel.gameObject.SetActive(false);
                home.SetActive(true);
            });
        }

        private void ChangeSong(int offset)
        {
            songIndex = (songIndex + offset + catalog.Length) % catalog.Length;
            RefreshSongSelection();
        }

        private void RefreshSongSelection()
        {
            if (catalog.Length == 0)
            {
                selectionTitle.text = "등록된 곡이 없습니다";
                return;
            }
            if(venueCaption!=null)venueCaption.text="공연장 · " + VenueName + "  ◀ 전환 ▶";
            var song = catalog[songIndex];
            var seconds = Mathf.RoundToInt((float)song.Duration);
            var record = SongRecords.Read(song);
            selectionTitle.text = song.Title;
            selectionDetails.text = $"{(song.RhythmOnly ? "연주 모드" : "기존 스테이지")}    ·    {song.Bpm:0.#} BPM    ·    {seconds / 60}:{seconds % 60:00}    ·    {song.Difficulty}";
            selectionRecord.text = record.Played
                ? $"최고 점수  {record.Score:N0}     최고 랭크  {record.Rank}"
                : "처음 플레이하는 곡";
        }

        private void StartSelectedSong()
        {
            selectedSong = catalog[songIndex];
            lastPlayedRecordId = selectedSong.RecordId;
            navigator.OpenStage();
        }

        private void CreateScorePanels()
        {
            score.Initialize(music, rhythm, battle, flow, qte);
            CreateRhythmHud();
            scoreHud = NewPanel("Chart HUD", 480, 142, new Vector3(0f, 1.32f, 2.05f), 2);
            scoreHud.localScale = Vector3.one * 0.00225f;
            modeLabel = Label(scoreHud, "", 0, 43, 460, 32, 24);
            targetLabel = Label(scoreHud, "", 0, 1, 460, 44, 34);
            timingTrack = Rect("Timing Track", scoreHud, 0, -42, 390, 10).gameObject.AddComponent<UnityEngine.UI.Image>();
            timingTrack.color = new Color32(48, 65, 83, 255);
            timingTrack.raycastTarget = false;
            timingFill = Rect("Timing Fill", timingTrack.transform, 0, 0, 0, 0).gameObject.AddComponent<UnityEngine.UI.Image>();
            timingFill.rectTransform.anchorMin = Vector2.zero;
            timingFill.rectTransform.offsetMin = timingFill.rectTransform.offsetMax = Vector2.zero;
            timingFill.raycastTarget = false;
            RegisterHud(scoreHud);
            chartPads = FindObjectsByType<DrumPad>(FindObjectsSortMode.None);
            CreateNoteRings();
            if (music.Song.TilePlaytest) CreateTilePlaytestHud();

            resultPanel = NewPanel("Stage Results", 850, 620, new Vector3(0, 1.62f, 1.95f), 5);
            resultPanel.localScale *= .87f;
            resultTitle = Label(resultPanel, "", 0, 246, 805, 88, 36);
            resultStats = Label(resultPanel, "", 0, 26, 800, 326, 28);
            MakeButton(resultPanel, "다시 플레이", -269, -229, 246, music.RestartPerformance);
            MakeButton(resultPanel, combatPractice ? "연습 메뉴" : "곡 선택", 0, -229, 246, () =>
            {
                openTutorialMenuOnLoad = combatPractice;
                openSelectorOnLoad = !combatPractice;
                navigator.OpenMainMenu();
            });
            MakeButton(resultPanel, "메인 메뉴", 269, -229, 246, navigator.OpenMainMenu);
            resultPanel.gameObject.SetActive(false);
            score.Finished += ShowResult;
            score.Reset += HideResult;
            ResetRhythmHud();
        }

        private void UpdateScoreHud()
        {
            if (scoreHud == null || !scoreHud.gameObject.activeSelf) return;
            SetHudPaused(paused);
            if (tilePanel != null) UpdateTilePlaytestHud();
            if (paused)
            {
                SetChartGuides(0, 0f);
                ShowNoteRings(0, 0f, false);
                return;
            }
            var now = Time.unscaledTime;
            if (now < nextHudRefresh) return;
            var elapsed = Mathf.Clamp(now - lastHudRefresh, 0f, .08f);
            lastHudRefresh = now;
            nextHudRefresh = now + .033f;
            UpdateStatusCards(elapsed, now);
            if (tilePanel != null) return;
            var mode = score.Mode;
            var preparing = battle.Phase == BattlePhase.Prepare;
            var counter = mode == PerformanceMode.BossQte;
            var hasTarget = score.TryGetChartCue(out var seconds, out var instruments) && !preparing && !counter;
            var fill = !counter && !preparing && mode == PerformanceMode.Fill;
            var challenge = !counter && !preparing && (hasTarget || mode == PerformanceMode.Challenge);
            scoreHud.GetComponent<Canvas>().enabled = preparing || fill || challenge || (!counter && score.ChallengeLead.HasValue);
            var leadWindow = Mathf.Clamp((float)music.BeatLength * 2f, 0.65f, 1.3f);
            var approach = hasTarget ? 1f - Mathf.Clamp01((float)seconds / leadWindow) : 0f;
            var strike = hasTarget && Mathf.Abs((float)seconds) <= rhythm.PerfectWindowMs / 1000f;
            Color tint = hasTarget ? CueColor(instruments) : new Color32(204, 226, 245, 255);
            var guided = hasTarget && seconds <= leadWindow ? instruments : 0;
            timingTrack.enabled = timingFill.enabled = guided != 0 || fill || preparing;
            var warning = (float)music.AttackWarningRemaining;
            var fillEnergy = Mathf.Clamp01((score.FillEnergy ?? (score.FillBonus - fillStartBonus) / 140f) + fillPulse * .20f);
            if (!fill)
            {
                fillStartBonus = score.FillBonus;
                fillPulse = 0f;
            }
            fillVisible = fill;
            fillPulse = Mathf.MoveTowards(fillPulse, 0f, elapsed * 3f);
            var warningBeat = Mathf.Max(1, Mathf.CeilToInt(warning / (float)music.BeatLength));
            var bar = preparing ? 1f - Mathf.Repeat(warning / (float)music.BeatLength, 1f) :
                fill ? fillEnergy : approach;
            timingFill.rectTransform.anchorMax = new Vector2(bar, 1f);
            timingFill.color = preparing ? WarningTint : fill ? FeverTint : tint;
            SetChartGuides(guided, strike ? .72f : .34f);
            ShowNoteRings(guided, approach, strike, fill);
            targetLabel.color = preparing ? WarningTint : fill ? FeverTint : tint;
            SetText(modeLabel, preparing ? "보스 공격 예고" : mode == PerformanceMode.BossQte ? "BOSS QTE" :
                mode == PerformanceMode.Fill ? "FILL ZONE" : hasTarget || mode == PerformanceMode.Challenge ? "CHALLENGE" :
                score.ChallengeLead.HasValue ? "CHALLENGE 예고" : "GROOVE");
            var target = preparing ? $"반격까지 {warningBeat}박" : mode switch
            {
                PerformanceMode.BossQte => "",
                PerformanceMode.Fill => score.FillSecondsLeft <= 1.1d ? "곧 자유연주" : $"다양한 악기  {score.FillVariety}종",
                _ when hasTarget => strike ? $"지금  {score.TargetLabel}" : score.TargetLabel,
                PerformanceMode.Challenge => "미션 마무리",
                _ => score.ChallengeLead is { } lead ? $"시작까지 {lead:0.0}초" : "자유연주"
            };
            SetText(targetLabel, target);
            var grade = score.LastGrade;
            var showGrade = challenge && PlayerSettings.Get(PlayerSettings.Option.HudJudgment) >= .5f;
            showGrade &= grade.HasValue && Time.unscaledTime < score.JudgmentUntil - (grade == RhythmGrade.Miss ? .22f : 0f);
            chartFeedback.color = grade switch
            {
                RhythmGrade.Perfect => new Color32(110, 244, 205, 255),
                RhythmGrade.Good => new Color32(255, 219, 143, 255),
                _ => new Color32(179, 189, 201, 255)
            };
            SetText(chartFeedback, showGrade ? grade.ToString().ToUpperInvariant() : "");
        }

        private static Color CueColor(int instruments)
        {
            for (var i = 1; i <= (int)DrumType.LeftCrash; i++)
                if (instruments == (1 << i)) return DrumPresentation.ColorFor((DrumType)i);
            return Color.white;
        }

        private void SetChartGuides(int instruments, float brightness)
        {
            if (chartPads == null) return;
            foreach (var pad in chartPads)
                if (pad != null) pad.SetChartGuide((instruments & (1 << (int)pad.Instrument)) != 0 ? brightness : 0f);
        }

        private static void SetText(UnityEngine.UI.Text label, string value)
        {
            if (label.text != value) label.text = value;
        }

        private void ShowResult(SongEndReason reason, bool best)
        {
            if (depthRoot != null) depthRoot.gameObject.SetActive(false);
            ResetRhythmHud();
            ResetTilePlaytestHud();
            scoreHud.gameObject.SetActive(false);
            foreach (var canvas in stageCanvases) canvas.enabled = false;
            playButton.gameObject.SetActive(false);
            var title = reason == SongEndReason.Victory ? "보스 격파" :
                reason == SongEndReason.Defeat ? "플레이어 패배" : "곡 완료";
            resultTitle.text = $"{title}\n{(combatPractice ? "보스전 연습" : music.Song.Title)}";
            var accuracy = score.Accuracy is { } value ? value.ToString("P1") : "—";
            var qteRate = score.QteAttempts == 0 ? "—" : ((float)score.QteSuccess / score.QteAttempts).ToString("P0");
            resultStats.text = $"{score.Score:N0}점    랭크 {score.Rank}    정확도 {accuracy}\n" +
                $"PERFECT {score.Perfect}    GOOD {score.Good}    MISS {score.Miss}\n" +
                (music.RhythmOnly ? $"최대 콤보 {score.MaxCombo}\n동작 성공 {score.TechniqueSuccess}    동작 보너스 +{score.TechniqueBonus}\n연타 {score.RollHits} · 교대 {score.RollAlternations} · 보너스 +{score.RollBonus}\nLIFT 성공 {score.LiftHits} · 양손 마무리 {score.LiftPairs}\n" :
                $"최대 콤보 {score.MaxCombo}    최고 FLOW {score.PeakFlow:0}\nQTE {score.QteSuccess}/{score.QteAttempts}    성공률 {qteRate}\n") +
                (score.UsesSections ? $"GROOVE +{score.GrooveBonus}    FILL +{score.FillBonus}\n" : "") +
                (score.AverageTimingMs is { } timing
                    ? $"빠름 {score.EarlyHits}    늦음 {score.LateHits}    ±1ms {score.CenterHits}\n평균 오차 {timing:+0.0;-0.0;0.0} ms\n"
                    : "타이밍 통계 없음\n") +
                (best ? "최고 기록 갱신" : " ");
            resultPanel.gameObject.SetActive(true);
            foreach (var graphic in resultPanel.GetComponentsInChildren<UnityEngine.UI.Graphic>())
            {
                graphic.canvasRenderer.SetAlpha(reason == SongEndReason.Victory ? .14f : 1f);
                graphic.CrossFadeAlpha(1f, reason == SongEndReason.Victory ? .85f : 0f, true);
            }
        }

        private void HideResult()
        {
            ResetRhythmHud();
            ResetTilePlaytestHud();
            resultPanel.gameObject.SetActive(false);
            foreach (var canvas in stageCanvases) canvas.enabled = true;
            scoreHud.gameObject.SetActive(true);
            scoreHud.GetComponent<Canvas>().enabled = false;
        }
    }
}
