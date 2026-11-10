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
        private SongData[] catalog;
        private int songIndex;
        private RectTransform selectionPanel;
        private UnityEngine.UI.Text selectionTitle;
        private UnityEngine.UI.Text selectionDetails;
        private UnityEngine.UI.Text selectionRecord;
        private RectTransform scoreHud;
        private UnityEngine.UI.Text pointsLabel;
        private UnityEngine.UI.Text targetLabel;
        private UnityEngine.UI.Text chartFeedback;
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
            selectionPanel = NewPanel("Song Selection", 850, 535, new Vector3(0, 1.55f, 2.30f), 4);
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
                MakeButton(selectionPanel, "이 곡으로 시작", 0, -111, 440, StartSelectedSong);
            MakeButton(selectionPanel, "뒤로", 0, -197, 330, () =>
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
            var song = catalog[songIndex];
            var seconds = Mathf.RoundToInt((float)song.Duration);
            var record = SongRecords.Read(song);
            selectionTitle.text = song.Title;
            selectionDetails.text = $"{song.Bpm:0.#} BPM    ·    {seconds / 60}:{seconds % 60:00}    ·    {song.Difficulty}";
            selectionRecord.text = record.Played
                ? $"최고 점수  {record.Score:N0}     최고 랭크  {record.Rank}"
                : "처음 플레이하는 곡";
        }

        private void StartSelectedSong()
        {
            selectedSong = catalog[songIndex];
            navigator.OpenStage();
        }

        private void CreateScorePanels()
        {
            score.Initialize(music, rhythm, battle, flow, qte);
            stageCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(c => c.enabled && c.renderMode == RenderMode.WorldSpace).ToArray();
            scoreHud = NewPanel("Chart HUD", 480, 151, new Vector3(1.04f, 1.94f, 2.6f), 2);
            pointsLabel = Label(scoreHud, "", 0, 49, 460, 44, 30);
            targetLabel = Label(scoreHud, "", 0, 1, 460, 48, 26);
            chartFeedback = Label(scoreHud, "", 0, -47, 460, 40, 25);

            resultPanel = NewPanel("Stage Results", 850, 620, new Vector3(0, 1.62f, 1.95f), 5);
            resultPanel.localScale *= .87f;
            resultTitle = Label(resultPanel, "", 0, 246, 805, 88, 36);
            resultStats = Label(resultPanel, "", 0, 26, 800, 326, 31);
            MakeButton(resultPanel, "다시 플레이", -269, -229, 246, battle.Restart);
            MakeButton(resultPanel, "곡 선택", 0, -229, 246, () =>
            {
                openSelectorOnLoad = true;
                navigator.OpenMainMenu();
            });
            MakeButton(resultPanel, "홈으로", 269, -229, 246, navigator.OpenMainMenu);
            resultPanel.gameObject.SetActive(false);
            score.Finished += ShowResult;
            score.Reset += HideResult;
        }

        private void UpdateScoreHud()
        {
            if (scoreHud == null || !scoreHud.gameObject.activeSelf) return;
            var visible = !paused;
            var canvas = scoreHud.GetComponent<Canvas>();
            if (canvas.enabled != visible) canvas.enabled = visible;
            if (!visible || Time.unscaledTime < nextHudRefresh) return;
            nextHudRefresh = Time.unscaledTime + .08f;
            var progress = music.Duration > 0 ? music.Position / music.Duration : 0;
            SetText(pointsLabel, $"{score.Score:N0}점    {score.Combo} COMBO    {progress:P0}");
            var target = score.NextTime is { } time
                ? $"목표  {score.TargetLabel}    {System.Math.Max(0d, time - music.Position):0.0}s"
                : score.Count > 0 ? "목표 노트 완료" : "자유 연주";
            if (score.UsesSections)
            {
                target = score.Mode switch
                {
                    PerformanceMode.BossQte => "BOSS QTE",
                    PerformanceMode.Challenge => $"CHALLENGE  ·  {target}",
                    PerformanceMode.Fill => $"FILL ZONE  ·  다양한 악기 연주  {score.FillVariety}종",
                    _ => score.ChallengeLead is { } lead ? $"CHALLENGE 예고  ·  {lead:0.0}s" : "GROOVE  ·  자유 연주"
                };
            }
            SetText(targetLabel, qte.IsActive ? "QTE 진행 중" : target);
            var judgment = Time.unscaledTime < score.JudgmentUntil && score.LastGrade is { } grade
                ? $"차트  {grade.ToString().ToUpperInvariant()}" : "";
            SetText(chartFeedback, score.UsesSections && score.Mode != PerformanceMode.Challenge ? "" : judgment);
        }

        private static void SetText(UnityEngine.UI.Text label, string value)
        {
            if (label.text != value) label.text = value;
        }

        private void ShowResult(SongEndReason reason, bool best)
        {
            scoreHud.gameObject.SetActive(false);
            foreach (var canvas in stageCanvases) canvas.enabled = false;
            playButton.gameObject.SetActive(false);
            var title = reason == SongEndReason.Victory ? "보스 격파" :
                reason == SongEndReason.Defeat ? "플레이어 패배" : "곡 완료";
            resultTitle.text = $"{title}\n{music.Song.Title}";
            var accuracy = score.Accuracy is { } value ? value.ToString("P1") : "—";
            var qteRate = score.QteAttempts == 0 ? "—" : ((float)score.QteSuccess / score.QteAttempts).ToString("P0");
            resultStats.text = $"{score.Score:N0}점    랭크 {score.Rank}    정확도 {accuracy}\n" +
                $"PERFECT {score.Perfect}    GOOD {score.Good}    MISS {score.Miss}\n" +
                $"최대 콤보 {score.MaxCombo}    최고 FLOW {score.PeakFlow:0}\n" +
                $"QTE {score.QteSuccess}/{score.QteAttempts}    성공률 {qteRate}\n" +
                (score.UsesSections ? $"GROOVE +{score.GrooveBonus}    FILL +{score.FillBonus}\n" : "") +
                (best ? "최고 기록 갱신" : " ");
            resultPanel.gameObject.SetActive(true);
        }

        private void HideResult()
        {
            resultPanel.gameObject.SetActive(false);
            foreach (var canvas in stageCanvases) canvas.enabled = true;
            scoreHud.gameObject.SetActive(true);
        }
    }
}
