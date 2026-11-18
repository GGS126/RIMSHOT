using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimshot
{
    public sealed class StageTutorial : MonoBehaviour
    {
        private const int SnareTiles = 4;
        private const int KitTiles = 5;
        private const int FlowPractice = 6;
        private const int BossWarning = 7;
        private const int CounterPractice = 8;
        private const int FeverPractice = 9;
        private const int Complete = 10;
        private const int FirstTileBeat = 4;
        private const int TileBeatSpacing = 2;
        private static readonly DrumType[] SnarePattern = { DrumType.Snare, DrumType.Snare, DrumType.Snare };
        private static readonly DrumType[] KitPattern = { DrumType.HiHat, DrumType.Snare, DrumType.Tom1 };
        private static readonly string[] Titles =
        {
            "스틱 조작", "악기 익히기", "자유 연주", "박자 맞추기",
            "스네어 타일", "악기 전환", "FLOW 쌓기", "보스 공격 예고", "반격 패턴", "피버", "연습 완료"
        };

        private StageMenuPanels menu;
        private BossBattle battle;
        private int tileIndex;
        private bool missedTile;
        private double tileFinishDsp;
        private bool tilePracticeInterrupted;
        private bool IsTilePractice => step is SnareTiles or KitTiles;
        private DrumType[] TilePattern => step == SnareTiles ? SnarePattern : KitPattern;
        private int NextTileBeat => FirstTileBeat + tileIndex * TileBeatSpacing;
        private double NextTileDsp => rhythm.BeatZeroDspTime + NextTileBeat * rhythm.BeatInterval;
        private RhythmManager rhythm;
        private FlowManager flow;
        private QteSequence qte;
        private AudioSource metronome;
        private UnityEngine.UI.Text title;
        private UnityEngine.UI.Text instruction;
        private UnityEngine.UI.Button previous;
        private UnityEngine.UI.Button next;
        private DrumPad[] pads;
        private Renderer[] bossRenderers;
        private RectTransform guide;
        private Vector3 centerPosition;
        private Vector3 centerScale;
        private readonly HashSet<DrumType> instruments = new();
        private int step;
        private int hits;
        private float initialFlow;
        private long lastBeat;
        private int pendingStep = -1;
        private bool resetting;

        public void Initialize(StageMenuPanels panels, BossBattle encounter, RhythmManager judge, FlowManager meter,
            QteSequence sequence,
            AudioSource tick, RectTransform guidePanel, UnityEngine.UI.Text heading, UnityEngine.UI.Text text,
            UnityEngine.UI.Button back, UnityEngine.UI.Button forward)
        {
            menu = panels;
            battle = encounter;
            rhythm = judge;
            flow = meter;
            qte = sequence;
            metronome = tick;
            guide = guidePanel;
            centerPosition = guide.position;
            centerScale = guide.localScale;
            title = heading;
            instruction = text;
            previous = back;
            next = forward;
            bossRenderers = battle.GetComponentsInChildren<Renderer>();
            pads = FindObjectsByType<DrumPad>(FindObjectsSortMode.None);
            foreach (var pad in pads) pad.Hit += OnHit;
            rhythm.Judged += OnJudged;
            flow.ValueChanged += OnFlow;
            qte.Result += OnQte;
            battle.SetSongMode(true);
            ResetStep();
        }

        private void OnDestroy()
        {
            if (pads == null) return;
            foreach (var pad in pads)
                if (pad != null) pad.Hit -= OnHit;
            if (rhythm != null) rhythm.Judged -= OnJudged;
            if (flow != null) flow.ValueChanged -= OnFlow;
            if (qte != null) qte.Result -= OnQte;
        }

        private void ResetStep(bool retry = false)
        {
            hits = 0;
            instruments.Clear();
            pendingStep = -1;
            tileIndex = 0;
            missedTile = false;
            tileFinishDsp = 0d;
            tilePracticeInterrupted = false;
            menu.ResetTutorialTiles();
            resetting = true;
            battle.Restart();
            battle.BeginSong();
            rhythm.SetBeatOrigin(AudioSettings.dspTime + 0.4);
            lastBeat = -1;
            initialFlow = flow.Current;
            if (step == BossWarning) battle.PrepareSongAttack();
            if (step == CounterPractice) battle.StartSongChallenge();
            var showBoss = step is BossWarning or CounterPractice;
            foreach (var visual in bossRenderers)
                visual.forceRenderingOff = !showBoss;
            guide.position = showBoss ? new Vector3(-1.50f, 2.08f, 2.6f) : centerPosition;
            guide.rotation = showBoss ? Quaternion.Euler(0f, -26f, 0f) : Quaternion.identity;
            guide.localScale = showBoss ? centerScale * .60f : centerScale;
            resetting = false;
            Refresh(retry);
        }

        public void Previous()
        {
            if (step <= 0) return;
            step--;
            ResetStep();
        }

        public void Next()
        {
            if (step == Complete || !next.gameObject.activeSelf) return;
            step++;
            ResetStep();
        }

        private void CompleteAction()
        {
            if (step >= Complete) return;
            pendingStep = step + 1;
        }

        private void Update()
        {
            if (battle == null || !battle.CanAcceptInput) return;
            if (pendingStep >= 0)
            {
                var retry = pendingStep == step;
                step = pendingStep;
                ResetStep(retry);
                return;
            }
            if (step == CounterPractice) battle.AdvanceSong(Time.deltaTime);
            if (IsTilePractice && tilePracticeInterrupted)
            {
                ResetStep();
                return;
            }
            var now = AudioSettings.dspTime;
            if (IsTilePractice) UpdateTilePractice(now);
            if (step != 3 && step != FlowPractice && !IsTilePractice) return;
            var beat = (long)Math.Floor(rhythm.GetBeatPosition(now));
            if (beat < 0 || beat == lastBeat) return;
            lastBeat = beat;
            metronome.PlayOneShot(metronome.clip, 0.50f * PlayerSettings.Get(PlayerSettings.Option.Sfx));
        }

        private void UpdateTilePractice(double now)
        {
            var pattern = TilePattern;
            var timing = PlayerSettings.Get(PlayerSettings.Option.Timing) / 1000d;
            // Give the stick sweep and its late-frame hit dispatch time to arrive.
            var lateWindow = rhythm.GoodWindowMs / 1000d + timing + .04d;
            while (tileIndex < pattern.Length && now > NextTileDsp + lateWindow)
                ResolveTile(RhythmGrade.Miss, 0d, now);
            if (tileIndex == pattern.Length && now >= tileFinishDsp)
                pendingStep = missedTile ? step : step + 1;
            menu.ShowTutorialTiles(pattern, tileIndex, NextTileDsp - now, TileBeatSpacing * rhythm.BeatInterval);
        }

        private void ResolveTile(RhythmGrade grade, double offsetSeconds, double now)
        {
            var pattern = TilePattern;
            menu.ShowTutorialJudgment(pattern[tileIndex], grade, offsetSeconds);
            missedTile |= grade == RhythmGrade.Miss;
            tileIndex++;
            if (tileIndex == pattern.Length) tileFinishDsp = now + .65d;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && IsTilePractice) tilePracticeInterrupted = true;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && IsTilePractice) tilePracticeInterrupted = true;
        }

        private void OnHit(DrumHit hit)
        {
            if (step == 1)
            {
                instruments.Add(hit.Instrument);
                if (instruments.Count >= pads.Length) CompleteAction();
                else Refresh();
            }
            else if (step == 2)
            {
                if (++hits >= 4) CompleteAction();
                else Refresh();
            }
        }

        private void OnJudged(RhythmJudgment judgment)
        {
            if (IsTilePractice)
            {
                var pattern = TilePattern;
                if (!resetting && !tilePracticeInterrupted && battle.CanAcceptInput &&
                    tileIndex < pattern.Length && judgment.BeatIndex == NextTileBeat &&
                    judgment.Grade != RhythmGrade.Miss && judgment.Hit.Instrument == pattern[tileIndex])
                    ResolveTile(judgment.Grade, judgment.OffsetMilliseconds / 1000d, AudioSettings.dspTime);
                return;
            }
            if (step != 3 || judgment.Grade == RhythmGrade.Miss) return;
            if (++hits >= 3) CompleteAction();
            else Refresh();
        }

        private void OnFlow(float value)
        {
            if (!resetting && step == FlowPractice && value >= initialFlow + 5f) CompleteAction();
        }

        private void OnQte(bool success)
        {
            if (step != CounterPractice) return;
            // Change steps after the current result dispatch finishes.
            pendingStep = success ? step + 1 : step;
        }

        private void Refresh(bool retry = false)
        {
            title.text = $"{step + 1} / {Titles.Length}    {Titles[step]}";
            instruction.text = step switch
            {
                0 => "양손 컨트롤러를 스틱처럼 쥐고 위에서 아래로 드럼을 치세요.\n왼쪽 스틱 위·아래로 드럼 높이를 맞춘 뒤 다음을 누르세요.",
                1 => $"일곱 패드를 각각 쳐 보세요. 킥은 오른손 트리거 또는 B로도 울릴 수 있어요.\nPC: A S D F G H Space  {instruments.Count} / {pads.Length}",
                2 => $"아무 악기나 네 번 연주하세요.  {hits} / 4",
                3 => $"메트로놈에 맞춰 PERFECT 또는 GOOD을 세 번 내세요.  {hits} / 3",
                SnareTiles when retry => "놓친 타일이 있어요. 스네어 3타를 다시 연습합니다.\n타일이 왼쪽 선에 닿을 때 스네어를 치세요.",
                SnareTiles => "스네어 타일이 오른쪽에서 옵니다.\n타일이 왼쪽 판정선에 닿는 순간 스네어를 치세요.",
                KitTiles when retry => "놓친 타일이 있어요. 같은 순서로 다시 연습합니다.\n하이햇 → 스네어 → 탐 1",
                KitTiles => "타일에 적힌 악기를 보면서 손을 옮겨 보세요.\n하이햇 → 스네어 → 탐 1",
                FlowPractice => "박자에 맞춰 FLOW를 5 올리세요. 쉬면 FLOW가 줄어듭니다.",
                BossWarning => "주황색 예고와 남은 박자를 보며 반격을 준비하세요.\n다음을 누르면 직접 반격을 연습합니다.",
                CounterPractice when retry => "반격 실패 · 같은 패턴을 다시 연습합니다.\n강조된 악기를 순서대로 치세요.",
                CounterPractice => "시간 안에 강조된 악기를 순서대로 치세요.\n패턴을 완료하면 다음 단계로 넘어갑니다.",
                FeverPractice => "FLOW가 90%에 도달하거나 곡의 지정 구간이 오면 피버가 발동합니다.\n타격 효과와 관객 반응이 강해집니다.",
                _ => "연습을 마쳤습니다. 홈으로를 눌러 첫 화면으로 돌아가세요."
            };
            previous.gameObject.SetActive(step > 0);
            next.gameObject.SetActive(step is 0 or BossWarning or FeverPractice);
        }
    }
}
