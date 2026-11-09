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
            "GRIP & STICKS", "SIX INSTRUMENTS", "FREE PLAY", "FIND THE BEAT",
            "BUILD FLOW", "BOSS WARNING", "COUNTER PATTERN", "FEVER", "PRACTICE COMPLETE"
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
        private readonly HashSet<DrumType> instruments = new();
        private int step;
        private int hits;
        private float initialFlow;
        private long lastBeat;
        private int pendingStep = -1;
        private bool resetting;

        public void Initialize(BossBattle encounter, RhythmManager judge, FlowManager meter, QteSequence sequence,
            AudioSource tick, UnityEngine.UI.Text heading, UnityEngine.UI.Text text,
            UnityEngine.UI.Button back, UnityEngine.UI.Button forward)
        {
            battle = encounter;
            rhythm = judge;
            flow = meter;
            qte = sequence;
            metronome = tick;
            title = heading;
            instruction = text;
            previous = back;
            next = forward;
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

        private void ResetStep()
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
            resetting = false;
            Refresh();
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
                step = pendingStep;
                ResetStep();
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

        private void Refresh()
        {
            title.text = $"{step + 1} / {Titles.Length}    {Titles[step]}";
            instruction.text = step switch
            {
                0 => "Use both controllers as sticks. Strike the surface from above.\nSelect NEXT when ready.",
                1 => $"Try each pad and right B for kick (PC: A S D F G Space).  {instruments.Count} / {pads.Length}",
                2 => $"Hit any instrument four times.  {hits} / 4",
                3 => $"Listen for the beat. PERFECT / GOOD score; MISS is outside the window.  {hits} / 3",
                4 => "Keep hitting in time to raise FLOW by five. Inactivity drains FLOW.",
                5 => "An amber warning means the boss is preparing. Select NEXT to practice the counter.",
                6 => "Hit the highlighted drums in order before time runs out. Mistakes reset this exercise.",
                7 => "FLOW 90% or a song cue can activate FEVER. Watch for brighter hits and crowd reactions.",
                _ => "You're ready for the stadium. Select MAIN MENU to leave practice."
            };
            previous.gameObject.SetActive(step > 0);
            next.gameObject.SetActive(step == 0 || step == 5 || step == 7);
        }
    }
}
