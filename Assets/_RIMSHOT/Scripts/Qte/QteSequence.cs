using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimshot
{
    public enum DrumLane { L, C, R }

    public sealed class QteSequence : MonoBehaviour
    {
        [SerializeField] private BossBattle battle;
        [SerializeField] private RhythmManager rhythm;
        [SerializeField] private FlowManager flow;
        [SerializeField] private DrumPad left;
        [SerializeField] private DrumPad center;
        [SerializeField] private DrumPad right;
        [SerializeField, Min(0f)] private float successFlow = 10f;
        [SerializeField, Min(0f)] private float failureFlow = 10f;

        private static readonly DrumLane[][] Patterns =
        {
            new[] { DrumLane.L, DrumLane.C, DrumLane.R },
            new[] { DrumLane.C, DrumLane.C, DrumLane.L },
            new[] { DrumLane.R, DrumLane.L, DrumLane.C, DrumLane.R }
        };

        private int nextPattern;
        private DrumLane[] pattern;
        public int Progress { get; private set; }
        public IReadOnlyList<DrumLane> Pattern => pattern ?? Array.Empty<DrumLane>();
        public bool IsActive => pattern != null;
        public float RemainingSeconds => IsActive ? battle.RemainingSeconds : 0f;

        public event Action ProgressChanged;
        public event Action<bool> Result;

        private void OnEnable()
        {
            if (battle == null)
                return;

            if (left != null) left.Hit += OnHit;
            if (center != null) center.Hit += OnHit;
            if (right != null) right.Hit += OnHit;
            battle.Changed += OnPhaseChanged;
            battle.Restarted += OnRestart;
            battle.ChallengeResolved += OnResolved;
            OnPhaseChanged();
        }

        private void OnDisable()
        {
            if (battle == null)
                return;

            if (left != null) left.Hit -= OnHit;
            if (center != null) center.Hit -= OnHit;
            if (right != null) right.Hit -= OnHit;
            battle.Changed -= OnPhaseChanged;
            battle.Restarted -= OnRestart;
            battle.ChallengeResolved -= OnResolved;
            pattern = null;
            SetRegularPlay(true);
        }

        private void OnPhaseChanged()
        {
            var regularPlay = battle.Phase == BattlePhase.FreePlay || battle.Phase == BattlePhase.Prepare;
            // 마지막 QTE 타격의 콜백이 끝날 때까지 일반 판정은 닫혀 있다.
            SetRegularPlay(regularPlay);
            if (battle.Phase == BattlePhase.Qte)
            {
                pattern = Patterns[nextPattern];
                nextPattern = (nextPattern + 1) % Patterns.Length;
                Progress = 0;
            }
            else
            {
                pattern = null;
            }
            ProgressChanged?.Invoke();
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

            var expectedPad = pattern[Progress] switch
            {
                DrumLane.L => left,
                DrumLane.C => center,
                _ => right
            };
            if (hit.Pad != expectedPad)
            {
                battle.ResolveChallenge(false);
                return;
            }

            Progress++;
            if (Progress == pattern.Length)
                battle.ResolveChallenge(true);
            else
                ProgressChanged?.Invoke();
        }

        private void OnResolved(bool success)
        {
            if (flow != null) flow.ApplyAdjustment(success ? successFlow : -failureFlow);
            Result?.Invoke(success);
        }

        private void OnRestart()
        {
            nextPattern = 0;
            if (flow != null) flow.ResetFlow();
        }
    }
}
