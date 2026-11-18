using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimshot
{
    public sealed class StageTutorial : MonoBehaviour
    {
        private const int Complete = 8;
        private static readonly string[] Titles =
        {
            "스틱 조작", "악기 익히기", "자유 연주", "박자 맞추기",
            "FLOW 쌓기", "보스 공격 예고", "반격 패턴", "피버", "연습 완료"
        };

        private BossBattle battle;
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

        public void Initialize(BossBattle encounter, RhythmManager judge, FlowManager meter, QteSequence sequence,
            AudioSource tick, RectTransform guidePanel, UnityEngine.UI.Text heading, UnityEngine.UI.Text text,
            UnityEngine.UI.Button back, UnityEngine.UI.Button forward)
        {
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
            resetting = true;
            battle.Restart();
            battle.BeginSong();
            rhythm.SetBeatOrigin(AudioSettings.dspTime + 0.4);
            lastBeat = -1;
            initialFlow = flow.Current;
            if (step == 5) battle.PrepareSongAttack();
            if (step == 6) battle.StartSongChallenge();
            var showBoss = step == 5 || step == 6;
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
            if (step == 6) battle.AdvanceSong(Time.deltaTime);
            if (step != 3 && step != 4) return;
            var beat = (long)Math.Floor(rhythm.GetBeatPosition(AudioSettings.dspTime));
            if (beat < 0 || beat == lastBeat) return;
            lastBeat = beat;
            metronome.PlayOneShot(metronome.clip, 0.50f * PlayerSettings.Get(PlayerSettings.Option.Sfx));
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
            if (step != 3 || judgment.Grade == RhythmGrade.Miss) return;
            if (++hits >= 3) CompleteAction();
            else Refresh();
        }

        private void OnFlow(float value)
        {
            if (!resetting && step == 4 && value >= initialFlow + 5f) CompleteAction();
        }

        private void OnQte(bool success)
        {
            if (step != 6) return;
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
                4 => "박자에 맞춰 FLOW를 5 올리세요. 쉬면 FLOW가 줄어듭니다.",
                5 => "주황색 예고와 남은 박자를 보며 반격을 준비하세요.\n다음을 누르면 직접 반격을 연습합니다.",
                6 when retry => "반격 실패 · 같은 패턴을 다시 연습합니다.\n강조된 악기를 순서대로 치세요.",
                6 => "시간 안에 강조된 악기를 순서대로 치세요.\n패턴을 완료하면 다음 단계로 넘어갑니다.",
                7 => "FLOW가 90%에 도달하거나 곡의 지정 구간이 오면 피버가 발동합니다.\n타격 효과와 관객 반응이 강해집니다.",
                _ => "연습을 마쳤습니다. 홈으로를 눌러 첫 화면으로 돌아가세요."
            };
            previous.gameObject.SetActive(step > 0);
            next.gameObject.SetActive(step == 0 || step == 5 || step == 7);
        }
    }
}
