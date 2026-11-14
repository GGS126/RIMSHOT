using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimshot
{
    public sealed class QteSequence : MonoBehaviour
    {
        [SerializeField] private BossBattle battle;
        [SerializeField] private RhythmManager rhythm;
        [SerializeField] private FlowManager flow;
        [SerializeField] private DrumPad[] instruments;
        [SerializeField, Min(0f)] private float successFlow = 6f;
        [SerializeField, Min(0f)] private float failureFlow = 10f;

        private static readonly DrumType[][] Patterns =
        {
            new[] { DrumType.Snare, DrumType.Tom1, DrumType.Tom2 },
            new[] { DrumType.HiHat, DrumType.Snare, DrumType.Crash },
            new[] { DrumType.Tom1, DrumType.Tom2, DrumType.Snare, DrumType.Crash },
            new[] { DrumType.Kick, DrumType.Snare, DrumType.Crash }
        };

        private static readonly DrumType[][] AuthoredPatterns =
        {
            new[] { DrumType.HiHat, DrumType.Snare, DrumType.Tom2, DrumType.Crash },
            new[] { DrumType.LeftCrash, DrumType.Snare, DrumType.Tom2, DrumType.Crash }
        };

        private MusicManager music;
        private double leftCrashTime;
        private double rightCrashTime;
        private DrumHand leftCrashHand;
        private DrumHand rightCrashHand;
        private int nextPattern;
        public SongChallenge Authored => battle != null ? battle.AuthoredChallenge : null;
        public bool HasPreview => Authored != null && battle.Phase == BattlePhase.Prepare;
        public float TotalAuthoredSeconds => Authored.DurationBeats * (float)music.BeatLength;
        public int RequiredRollHits => Mathf.Max(1, Authored.RollHits);
        public double CueTime(float beat) => music.ChallengeAnchor + beat * music.BeatLength;
        private DrumType[] pattern;
        public int Progress { get; private set; }
        public float CounterStrikeStrength { get; private set; } = .5f;
        public IReadOnlyList<DrumType> Pattern => pattern ?? Array.Empty<DrumType>();
        public bool IsActive => pattern != null;
        public float RemainingSeconds => IsActive ? battle.RemainingSeconds : 0f;
        public float TotalSeconds => battle.ChallengeSeconds;
        public bool CanAcceptInput => battle != null && battle.CanAcceptInput;

        public event Action ProgressChanged;
        public event Action<bool> Result;

        private void OnEnable()
        {
            if (battle == null)
                return;

            music = FindAnyObjectByType<MusicManager>();
            if (instruments != null)
                foreach (var pad in instruments)
                    if (pad != null) pad.Hit += OnHit;
            battle.Changed += OnPhaseChanged;
            battle.Restarted += OnRestart;
            battle.ChallengeResolved += OnResolved;
            OnPhaseChanged();
        }

        private void OnDisable()
        {
            if (battle == null)
                return;

            if (instruments != null)
                foreach (var pad in instruments)
                    if (pad != null) pad.Hit -= OnHit;
            battle.Changed -= OnPhaseChanged;
            battle.Restarted -= OnRestart;
            battle.ChallengeResolved -= OnResolved;
            pattern = null;
            UpdateGuide();
            SetRegularPlay(true);
        }

        private void OnPhaseChanged()
        {
            var regularPlay = battle.Phase == BattlePhase.FreePlay || battle.Phase == BattlePhase.Prepare;
            // 마지막 QTE 타격의 콜백이 끝날 때까지 일반 판정은 닫혀 있다.
            SetRegularPlay(regularPlay);
            if (battle.Phase == BattlePhase.Qte)
            {
                var authored = battle.SongChallengePattern - 1;
                if (Authored != null)
                {
                    pattern = Authored.Kind == SongChallengeKind.ChargeBlock
                        ? new[] { Authored.RollInstrument }
                        : Authored.Kind == SongChallengeKind.DualCrash
                            ? new[] { DrumType.LeftCrash, DrumType.Crash }
                            : Array.ConvertAll(Authored.Notes ?? Array.Empty<SongNote>(), note => note.Instrument);
                    leftCrashTime = rightCrashTime = double.NegativeInfinity;
                    leftCrashHand = rightCrashHand = DrumHand.None;
                }
                else if (authored >= 0 && authored < Patterns.Length)
                    pattern = Patterns[authored];
                else if (authored >= Patterns.Length && authored < Patterns.Length + AuthoredPatterns.Length)
                    pattern = AuthoredPatterns[authored - Patterns.Length];
                else
                {
                    pattern = Patterns[nextPattern];
                    nextPattern = (nextPattern + 1) % Patterns.Length;
                }
                Progress = 0;
                CounterStrikeStrength = .5f;
            }
            else
            {
                pattern = null;
            }
            UpdateGuide();
            ProgressChanged?.Invoke();
        }

        private void UpdateGuide()
        {
            if (instruments == null)
                return;
            foreach (var pad in instruments)
                if (pad != null) pad.SetGuided(IsActive && pattern.Length != 0 &&
                    (Authored?.Kind == SongChallengeKind.DualCrash ? Array.IndexOf(pattern, pad.Instrument) >= 0 :
                        pad.Instrument == pattern[Mathf.Min(Progress, pattern.Length - 1)]));
        }

        private void SetRegularPlay(bool active)
        {
            if (rhythm != null) rhythm.SetJudgmentsEnabled(active);
            if (flow != null) flow.SetRhythmActive(active);
        }

        private void OnHit(DrumHit hit)
        {
            if (!IsActive || !battle.CanAcceptInput)
                return;

            if (Authored != null)
            {
                AcceptAuthoredHit(hit);
                return;
            }

            if (hit.Instrument != pattern[Progress])
            {
                battle.ResolveChallenge(false);
                return;
            }

            Progress++;
            if (Progress == pattern.Length)
            {
                CounterStrikeStrength = hit.Strength;
                battle.ResolveChallenge(true);
            }
            else
            {
                UpdateGuide();
                ProgressChanged?.Invoke();
            }
        }

        private void AcceptAuthoredHit(DrumHit hit)
        {
            if (music == null || music.State != MusicState.Playing)
                return;
            var cue = Authored;
            var time = music.SongTimeAt(hit.DspTime) - PlayerSettings.Get(PlayerSettings.Option.Timing) / 1000d;
            if (time < music.ChallengeAnchor || time > CueTime(cue.DurationBeats))
                return;

            switch (cue.Kind)
            {
                case SongChallengeKind.ChargeBlock:
                    if (hit.Instrument != cue.RollInstrument) return;
                    Progress++;
                    if (Progress < RequiredRollHits) break;
                    CompleteAuthored(hit);
                    return;
                case SongChallengeKind.DualCrash:
                    if (cue.Notes == null || cue.Notes.Length == 0 || hit.Hand == DrumHand.None ||
                        Math.Abs(time - CueTime(cue.Notes[0].Beat)) > .15d) return;
                    if (hit.Instrument == DrumType.LeftCrash)
                    {
                        leftCrashTime = time;
                        leftCrashHand = hit.Hand;
                    }
                    else if (hit.Instrument == DrumType.Crash)
                    {
                        rightCrashTime = time;
                        rightCrashHand = hit.Hand;
                    }
                    else return;
                    Progress = 1;
                    if (leftCrashHand == rightCrashHand ||
                        Math.Abs(leftCrashTime - rightCrashTime) > Mathf.Max(.01f, cue.CrashSeparation)) break;
                    Progress = 2;
                    CompleteAuthored(hit);
                    return;
                default:
                    if (cue.Notes == null || Progress >= cue.Notes.Length) return;
                    var target = cue.Notes[Progress];
                    if (hit.Instrument != target.Instrument || Math.Abs(time - CueTime(target.Beat)) > .15d) return;
                    Progress++;
                    if (Progress < cue.Notes.Length) break;
                    CompleteAuthored(hit);
                    return;
            }
            UpdateGuide();
            ProgressChanged?.Invoke();
        }

        private void CompleteAuthored(DrumHit hit)
        {
            CounterStrikeStrength = hit.Strength;
            battle.ResolveChallenge(true);
        }

        private void OnResolved(bool success)
        {
            if (flow != null) flow.ApplyAdjustment(success ? successFlow : -failureFlow);
            Result?.Invoke(success);
        }

        private void OnRestart()
        {
            nextPattern = 0;
            CounterStrikeStrength = .5f;
            if (flow != null) flow.ResetFlow();
        }
    }
}
