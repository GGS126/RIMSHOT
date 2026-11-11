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

        private int nextPattern;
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
                if (authored >= 0 && authored < Patterns.Length)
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
                if (pad != null) pad.SetGuided(IsActive && pad.Instrument == pattern[Progress]);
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
