using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private const double TileHorizon = 1.55d;
        private readonly StageScore.TileCue[] tileCues = new StageScore.TileCue[5];
        private readonly RectTransform[] tiles = new RectTransform[5];
        private readonly Text[] tileLabels = new Text[5];
        private readonly Image[] tileFaces = new Image[5];
        private RectTransform tilePanel;
        private Canvas tileCanvas;
        private Text tileResult;
        private float tileResultUntil;
        private int tileHitMask;

        private void CreateTilePlaytestHud()
        {
            tilePanel = NewPanel("Tile Playtest", 620, 154, new Vector3(0f, 1.34f, 1.95f), 2);
            tilePanel.localScale = Vector3.one * .0017f;
            RegisterHud(tilePanel);
            tilePanel.GetComponent<Image>().color = new Color32(8, 21, 36, 148);
            tileCanvas = tilePanel.GetComponent<Canvas>();
            var line = Rect("Strike Line", tilePanel, -176f, 0f, 5f, 136f).gameObject.AddComponent<Image>();
            line.raycastTarget = false;
            line.color = CyanTint;
            tileResult = Label(tilePanel, "", 82f, -55f, 420f, 34f, 24);
            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = Rect("Approaching Note", tilePanel, 0f, 0f, 79f, 30f);
                tiles[i] = tile;
                tileFaces[i] = tile.gameObject.AddComponent<Image>();
                tileFaces[i].raycastTarget = false;
                tileLabels[i] = Label(tile, "", 0f, 0f, 78f, 29f, 18);
                tileLabels[i].color = new Color32(12, 25, 36, 255);
            }
            score.TileResolved += OnTileResolved;
            scoreHud.GetComponent<Canvas>().enabled = false;
        }

        private void AddTileComparisonButtons()
        {
            var ring = MakeButton(pausePanel, "", -145f, -187f, 266f, () => { }, 43f);
            var mix = MakeButton(pausePanel, "", 145f, -187f, 266f, () => { }, 43f);
            ConfigureComparisonButton(ring, PlayerSettings.Option.TileRing, "A · 타일", "C · 타일 + 링");
            ConfigureComparisonButton(mix, PlayerSettings.Option.TileMix, "믹스 · 기본", "믹스 · 어택");
        }

        private static void ConfigureComparisonButton(Button button, PlayerSettings.Option option, string off, string on)
        {
            var caption = button.GetComponentInChildren<Text>();
            void Refresh() => caption.text = PlayerSettings.Get(option) >= .5f ? on : off;
            button.onClick.AddListener(() =>
            {
                PlayerSettings.Set(option, PlayerSettings.Get(option) >= .5f ? 0f : 1f);
                Refresh();
            });
            Refresh();
        }

        private void OnTileResolved(DrumType instrument, RhythmGrade grade, double offset)
        {
            var now = Time.unscaledTime;
            if (now >= tileResultUntil) tileHitMask = 0;
            if (grade != RhythmGrade.Miss) tileHitMask |= 1 << (int)instrument;
            tileResultUntil = now + .26f;
            tileResult.color = grade == RhythmGrade.Miss ? WarningTint : CyanTint;
            var feedback = grade == RhythmGrade.Good ? (offset < 0d ? "GOOD · 빠름" : "GOOD · 늦음") :
                grade == RhythmGrade.Perfect ? "PERFECT" : "MISS";
            SetText(tileResult, feedback);
        }

        private void ResetTilePlaytestHud()
        {
            if (tilePanel == null) return;
            tileCanvas.enabled = false;
            tileHitMask = 0;
            tileResultUntil = 0f;
            SetText(tileResult, "");
        }

        private void UpdateTilePlaytestHud()
        {
            var visible = !paused && music.State == MusicState.Playing && (qte == null || qte.Authored == null) && battle.Phase != BattlePhase.Recovery;
            tileCanvas.enabled = visible;
            if (!visible)
            {
                ShowNoteRings(0, 0f, false);
                return;
            }
            var count = score.ReadTileCues(tileCues, TileHorizon);
            var row = 0;
            var mask = 0;
            for (var i = 0; i < tiles.Length; i++)
            {
                tiles[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                var cue = tileCues[i];
                row = i > 0 && System.Math.Abs(cue.Seconds - tileCues[i - 1].Seconds) < .001d ? row + 1 : 0;
                var remaining = Mathf.Clamp01((float)(cue.Seconds / TileHorizon));
                tiles[i].anchoredPosition = new Vector2(-176f + remaining * 421f, 32f - row * 34f);
                tileFaces[i].color = Color.Lerp(DrumPresentation.ColorFor(cue.Instrument), Color.white, .35f * (1f - remaining));
                SetText(tileLabels[i], cue.Instrument switch
                {
                    DrumType.HiHat => "하이햇",
                    DrumType.Snare => "스네어",
                    DrumType.Kick => "킥",
                    _ => DrumPresentation.Label(cue.Instrument)
                });
                if (System.Math.Abs(cue.Seconds - tileCues[0].Seconds) < .001d) mask |= 1 << (int)cue.Instrument;
            }

            var showResult = Time.unscaledTime < tileResultUntil;
            tileResult.enabled = showResult && PlayerSettings.Get(PlayerSettings.Option.HudJudgment) >= .5f;
            if (PlayerSettings.Get(PlayerSettings.Option.TileRing) < .5f)
            {
                ShowNoteRings(0, 0f, false);
                return;
            }
            var approach = count > 0 ? 1f - Mathf.Clamp01((float)(tileCues[0].Seconds / TileHorizon)) : 0f;
            var hitMask = showResult ? tileHitMask : 0;
            ShowNoteRings(mask | hitMask, approach, false);
            for (var i = 0; i < noteRings.Length; i++)
            {
                var ring = noteRings[i];
                if (ring == null || !ring.enabled) continue;
                var instrument = chartPads[i].Instrument;
                var hit = (hitMask & (1 << (int)instrument)) != 0;
                var intensity = hit ? 1f : Mathf.Lerp(.32f, .83f, approach);
                var color = Color.Lerp(PanelTint, hit ? Color.white : DrumPresentation.ColorFor(instrument), intensity);
                noteTint.SetColor(BaseColor, color);
                noteTint.SetColor(TintColor, color);
                ring.SetPropertyBlock(noteTint);
            }
        }
    }
}
