using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        private const float StrikeX = -205f;
        private const double TileHorizon = 1.55d;
        private readonly StageScore.TileCue[] tileCues = new StageScore.TileCue[5];
        private readonly RectTransform[] tiles = new RectTransform[5];
        private readonly Text[] tileLabels = new Text[5];
        private readonly Image[] tileFaces = new Image[5];
        private const float SymbolY = 16f;
        private const float SymbolSize = 45f;
        private readonly RhythmNoteShape[] symbols = new RhythmNoteShape[5];
        private RhythmNoteShape strikeRing;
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
            var strikeLine = Rect("Strike Line", tilePanel, StrikeX, 0f, 5f, 136f).gameObject.AddComponent<Image>();
            strikeLine.raycastTarget = false;
            strikeLine.color = CyanTint;
            if (music.Song.SymbolNotes)
            {
                strikeLine.enabled = false;
                strikeRing = Rect("Strike Ring", tilePanel, StrikeX, SymbolY, 53f, 53f)
                    .gameObject.AddComponent<RhythmNoteShape>();
                strikeRing.Configure(32, true);
                strikeRing.raycastTarget = false;
                strikeRing.color = CyanTint;
            }
            tileResult = Label(tilePanel, "", 0f, -63f, 530f, 25f, 23);
            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = Rect("Approaching Note", tilePanel, 0f, 0f, 108f, 38f);
                tiles[i] = tile;
                tileFaces[i] = tile.gameObject.AddComponent<Image>();
                tileFaces[i].raycastTarget = false;
                tileLabels[i] = Label(tile, "", 0f, 0f, 105f, 38f, 23);
                tileLabels[i].color = new Color32(12, 25, 36, 255);
                if (music.Song.SymbolNotes)
                {
                    tileFaces[i].enabled = false;
                    symbols[i] = Rect("Note Shape", tile, 0f, 0f, SymbolSize, SymbolSize)
                        .gameObject.AddComponent<RhythmNoteShape>();
                    symbols[i].raycastTarget = false;
                    tileLabels[i].rectTransform.anchoredPosition = new Vector2(0f, -37f);
                    tileLabels[i].rectTransform.sizeDelta = new Vector2(75f, 30f);
                    tileLabels[i].fontSize = 16;
                    tileLabels[i].color = Color.white;
                }
            }
            score.TileResolved += OnTileResolved;
            scoreHud.GetComponent<Canvas>().enabled = false;
        }

        private void AddTileComparisonButtons()
        {
            var ring = MakeButton(pausePanel, "", -145f, -187f, 266f, () => { }, 43f);
            var mix = MakeButton(pausePanel, "", 145f, -187f, 266f, () => { }, 43f);
            ConfigureComparisonButton(ring, PlayerSettings.Option.TileRing, "드럼 안내 링 · 끔", "드럼 안내 링 · 켬");
            ConfigureComparisonButton(mix, PlayerSettings.Option.TileMix, "배경음 · 기본", "배경음 · 타격 강조");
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
            var visible = !paused && music.State == MusicState.Playing && (qte == null || (!qte.IsActive && qte.Authored == null)) && battle.Phase != BattlePhase.Recovery;
            tileCanvas.enabled = visible;
            if (!visible)
            {
                ShowNoteRings(0, 0f, false);
                return;
            }
            var count = score.ReadTileCues(tileCues, TileHorizon);
            var mask = 0;
            var upcoming = 0;
            while (upcoming < count && System.Math.Abs(tileCues[upcoming].Seconds - tileCues[0].Seconds) < .001d)
            {
                mask |= 1 << (int)tileCues[upcoming].Instrument;
                upcoming++;
            }
            var approach = count > 0 ? 1f - Mathf.Clamp01((float)(tileCues[0].Seconds / TileHorizon)) : 0f;
            if (strikeRing != null) UpdateSymbolNotes(count, approach);
            else UpdateMovingTiles(count);

            var showResult = Time.unscaledTime < tileResultUntil;
            tileResult.enabled = showResult && PlayerSettings.Get(PlayerSettings.Option.HudJudgment) >= .5f;
            if (PlayerSettings.Get(PlayerSettings.Option.TileRing) < .5f)
            {
                ShowNoteRings(0, 0f, false);
                return;
            }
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
        private void UpdateMovingTiles(int count)
        {
            // Alternate rows for close notes so larger labels remain readable.
            var rightEdge = float.NegativeInfinity;
            var row = 0;
            for (var i = 0; i < tiles.Length; i++)
            {
                var visible = i < count;
                if (visible)
                {
                    var cue = tileCues[i];
                    var remaining = Mathf.Clamp01((float)(cue.Seconds / TileHorizon));
                    var x = StrikeX + remaining * 455f;
                    var simultaneous = i > 0 && System.Math.Abs(cue.Seconds - tileCues[i - 1].Seconds) < .001d;
                    row = simultaneous || x < rightEdge + 110f ? (row + 1) % 3 : 0;
                    tiles[i].anchoredPosition = new Vector2(x, 45f - row * 39f);
                    tileFaces[i].color = Color.Lerp(DrumPresentation.ColorFor(cue.Instrument), Color.white, .24f * (1f - remaining));
                    SetText(tileLabels[i], GuideName(cue.Instrument));
                    rightEdge = x;
                }
                tiles[i].gameObject.SetActive(visible);
            }
        }

        private void UpdateSymbolNotes(int count, float approach)
        {
            strikeRing.color = count > 0 && tileCues[0].Seconds <= .065d
                ? Color.white : Color.Lerp(new Color32(106, 163, 188, 255), CyanTint, approach);
            var previousX = float.NegativeInfinity;
            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                var visible = i < count;
                if (visible)
                {
                    var cue = tileCues[i];
                    var remaining = Mathf.Clamp01((float)(cue.Seconds / TileHorizon));
                    var x = StrikeX + remaining * 455f;
                    // Preserve the target time on screen. Tight followers appear as the lane clears.
                    visible = x >= previousX + 60f;
                    if (visible)
                    {
                        tile.anchoredPosition = new Vector2(x, SymbolY);
                        var sides = cue.Instrument switch
                        {
                            DrumType.Kick => 32,
                            DrumType.Snare => 4,
                            DrumType.HiHat => 3,
                            DrumType.Tom1 or DrumType.Tom2 => 6,
                            _ => 8
                        };
                        symbols[i].Configure(sides, false);
                        symbols[i].color = DrumPresentation.ColorFor(cue.Instrument);
                        SetText(tileLabels[i], GuideName(cue.Instrument));
                        previousX = x;
                    }
                }
                tile.gameObject.SetActive(visible);
            }
        }

        private static string GuideName(DrumType instrument) => instrument switch
        {
            DrumType.LeftCrash => "왼 크래시",
            DrumType.Crash => "오른 크래시",
            DrumType.HiHat => "하이햇",
            DrumType.Snare => "스네어",
            DrumType.Kick => "킥",
            DrumType.Tom1 => "탐 1",
            DrumType.Tom2 => "탐 2",
            _ => DrumPresentation.Label(instrument)
        };

    }
}
