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
        private static readonly DrumType[] PadOrder =
        {
            DrumType.LeftCrash, DrumType.HiHat, DrumType.Tom1, DrumType.Snare,
            DrumType.Kick, DrumType.Tom2, DrumType.Crash
        };
        private readonly Text[] padLabels = new Text[PadOrder.Length];
        private readonly Image[] padFaces = new Image[PadOrder.Length];
        private readonly RectTransform[] targetFrames = new RectTransform[2];
        private const float LaneStrikeY = -25f;
        private Image strikeLine;
        private Image cueProgress;
        private Text nextCue;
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
            strikeLine = Rect("Strike Line", tilePanel, -205f, 0f, 5f, 136f).gameObject.AddComponent<Image>();
            strikeLine.raycastTarget = false;
            strikeLine.color = CyanTint;
            tileResult = Label(tilePanel, "", 0f, -63f, 530f, 25f, 23);
            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = Rect("Approaching Note", tilePanel, 0f, 0f, 108f, 38f);
                tiles[i] = tile;
                tileFaces[i] = tile.gameObject.AddComponent<Image>();
                tileFaces[i].raycastTarget = false;
                tileLabels[i] = Label(tile, "", 0f, 0f, 105f, 38f, 23);
                tileLabels[i].color = new Color32(12, 25, 36, 255);
            }
            var style = music.Song.RhythmGuide;
            strikeLine.enabled = style == RhythmGuideStyle.MovingTiles;
            if (style == RhythmGuideStyle.FallingLanes)
            {
                strikeLine.enabled = true;
                strikeLine.rectTransform.anchoredPosition = new Vector2(0f, LaneStrikeY);
                strikeLine.rectTransform.sizeDelta = new Vector2(568f, 4f);
                for (var i = 0; i < PadOrder.Length; i++)
                    Label(tilePanel, GuideName(PadOrder[i], true), (i - 3) * 80f, -43f, 79f, 26f, 17);
            }
            if (style == RhythmGuideStyle.TargetFrame)
            {
                for (var i = 0; i < targetFrames.Length; i++)
                {
                    var frame = Rect("Timing Frame", tilePanel, 0f, 0f, 148f, 58f);
                    targetFrames[i] = frame;
                    for (var j = 0; j < 4; j++)
                    {
                        var horizontal = j < 2;
                        var side = j % 2 == 0 ? -1f : 1f;
                        var edge = Rect("Frame Edge", frame, horizontal ? 0f : side * 74f,
                            horizontal ? side * 29f : 0f, horizontal ? 148f : 3f, horizontal ? 3f : 58f)
                            .gameObject.AddComponent<Image>();
                        edge.color = CyanTint;
                        edge.raycastTarget = false;
                    }
                    frame.SetAsLastSibling();
                }
            }
            if (style == RhythmGuideStyle.FocusCard)
            {
                nextCue = Label(tilePanel, "", 169f, 15f, 225f, 45f, 25);
                var track = Rect("Approach Track", tilePanel, -111f, -28f, 315f, 7f);
                track.gameObject.AddComponent<Image>().color = new Color32(66, 82, 102, 255);
                cueProgress = Rect("Approach Fill", track, 0f, 0f, 0f, 0f).gameObject.AddComponent<Image>();
                cueProgress.rectTransform.anchorMin = Vector2.zero;
                cueProgress.rectTransform.anchorMax = Vector2.up;
                cueProgress.rectTransform.offsetMin = cueProgress.rectTransform.offsetMax = Vector2.zero;
                cueProgress.color = CyanTint;
            }
            if (style == RhythmGuideStyle.BeatPads)
                for (var i = 0; i < PadOrder.Length; i++)
                {
                    var pad = Rect("Beat Pad", tilePanel, (i - 3) * 83f, 10f, 77f, 52f);
                    padFaces[i] = pad.gameObject.AddComponent<Image>();
                    padLabels[i] = Label(pad, GuideName(PadOrder[i], true), 0f, 0f, 75f, 50f, 20);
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
            switch (music.Song.RhythmGuide)
            {
                case RhythmGuideStyle.FocusCard:
                    UpdateFocusCard(count, upcoming, approach);
                    break;
                case RhythmGuideStyle.BeatPads:
                    UpdateBeatPads(mask, approach);
                    break;
                case RhythmGuideStyle.FallingLanes:
                    UpdateFallingLanes(count);
                    break;
                case RhythmGuideStyle.TargetFrame:
                    UpdateTargetFrame(upcoming);
                    break;
                default:
                    UpdateMovingTiles(count);
                    break;
            }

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
                    var x = -205f + remaining * 455f;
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

        private void UpdateFocusCard(int count, int upcoming, float approach)
        {
            for (var i = 0; i < tiles.Length; i++)
            {
                var visible = i < upcoming;
                tiles[i].gameObject.SetActive(visible);
                if (!visible) continue;
                var cue = tileCues[i];
                tiles[i].sizeDelta = new Vector2(148f, 61f);
                tiles[i].anchoredPosition = new Vector2(-188f + i % 2 * 154f, 20f - i / 2 * 53f);
                tileLabels[i].rectTransform.sizeDelta = new Vector2(145f, 60f);
                tileLabels[i].fontSize = 30;
                tileFaces[i].color = Color.Lerp(DrumPresentation.ColorFor(cue.Instrument), Color.white, .42f * approach);
                SetText(tileLabels[i], GuideName(cue.Instrument));
            }
            SetText(nextCue, upcoming < count ? "다음  " + GuideName(tileCues[upcoming].Instrument) : "");
            cueProgress.rectTransform.anchorMax = new Vector2(approach, 1f);
        }

        private void UpdateBeatPads(int mask, float approach)
        {
            foreach (var tile in tiles) tile.gameObject.SetActive(false);
            for (var i = 0; i < PadOrder.Length; i++)
            {
                var pad = PadOrder[i];
                var idle = new Color32(28, 46, 66, 255);
                var active = (mask & (1 << (int)pad)) != 0;
                padFaces[i].color = active
                    ? Color.Lerp(idle, DrumPresentation.ColorFor(pad), Mathf.Lerp(.38f, .9f, approach))
                    : idle;
                padLabels[i].color = active && approach >= .45f ? new Color32(12, 25, 36, 255) : Color.white;
                padFaces[i].rectTransform.localScale = Vector3.one * (active ? 1f + .07f * approach : 1f);
            }
        }

        private void UpdateFallingLanes(int count)
        {
            // Show closer notes in front when two notes share a lane.
            for (var i = tiles.Length - 1; i >= 0; i--)
            {
                var tile = tiles[i];
                tile.gameObject.SetActive(i < count);
                if (i >= count) continue;
                var cue = tileCues[i];
                var lane = System.Array.IndexOf(PadOrder, cue.Instrument);
                var remaining = Mathf.Clamp01((float)(cue.Seconds / TileHorizon));
                tile.sizeDelta = new Vector2(68f, 17f);
                tile.anchoredPosition = new Vector2((lane - 3) * 80f, LaneStrikeY + remaining * 91f);
                tile.SetAsLastSibling();
                tileFaces[i].color = DrumPresentation.ColorFor(cue.Instrument);
                SetText(tileLabels[i], "");
            }
        }

        private void UpdateTargetFrame(int upcoming)
        {
            for (var i = 0; i < tiles.Length; i++)
            {
                var visible = i < upcoming && i < targetFrames.Length;
                tiles[i].gameObject.SetActive(visible);
                if (i < targetFrames.Length) targetFrames[i].gameObject.SetActive(visible);
                if (!visible) continue;
                var cue = tileCues[i];
                var center = new Vector2(upcoming == 1 ? 0f : (i == 0 ? -124f : 124f), 10f);
                tiles[i].sizeDelta = new Vector2(148f, 58f);
                tiles[i].anchoredPosition = center;
                tileLabels[i].rectTransform.sizeDelta = new Vector2(145f, 55f);
                tileLabels[i].fontSize = 28;
                tileFaces[i].color = DrumPresentation.ColorFor(cue.Instrument);
                SetText(tileLabels[i], GuideName(cue.Instrument));

                var frame = targetFrames[i];
                var remaining = Mathf.Clamp01((float)(cue.Seconds / TileHorizon));
                frame.anchoredPosition = center;
                frame.localScale = Vector3.one * Mathf.Lerp(1.04f, 1.72f, remaining);
            }
        }

        private static string GuideName(DrumType instrument, bool compact = false) => instrument switch
        {
            DrumType.LeftCrash => compact ? "왼 심벌" : "왼 크래시",
            DrumType.Crash => compact ? "오른 심벌" : "오른 크래시",
            DrumType.HiHat => "하이햇",
            DrumType.Snare => "스네어",
            DrumType.Kick => "킥",
            DrumType.Tom1 => "탐 1",
            DrumType.Tom2 => "탐 2",
            _ => DrumPresentation.Label(instrument)
        };

    }
}
