using System;
using UnityEngine;

namespace Rimshot
{
    public enum CrowdCue { Clap, Cheer, Fever, Victory, Finale }

    public sealed class CrowdHype : MonoBehaviour
    {
        [SerializeField] private RhythmManager rhythm;
        [SerializeField] private FlowManager flow;
        [SerializeField] private QteSequence qte;
        [SerializeField] private BossBattle battle;
        [SerializeField] private FeverMode fever;
        [SerializeField, Range(0, 100)] private float initialHype = 20;
        [SerializeField, Min(0)] private float perfectGain = 3;
        [SerializeField, Min(0)] private float goodGain = 1;
        [SerializeField, Min(0)] private float missLoss = 4;
        [SerializeField, Min(2)] private int streakLength = 4;
        [SerializeField, Min(0)] private float streakGain = 5;
        [SerializeField, Min(0)] private float qteSuccessGain = 16;
        [SerializeField, Min(0)] private float qteFailureLoss = 12;
        [SerializeField, Range(0, 100)] private float feverFloor = 90;
        [SerializeField, Range(0, 1)] private float flowWeight = 0.24f;

        private int streak;
        private BattlePhase lastPhase;
        public float Value { get; private set; }
        // FLOW reinforces the presentation without scoring the same hit a second time.
        public float Energy => fever.IsActive || battle.Phase == BattlePhase.Victory
            ? 1f : Mathf.Clamp01(Mathf.Lerp(Value / 100f, flow.Normalized, flowWeight));
        public event Action<CrowdCue> Cue;

        private void OnEnable()
        {
            ResetHype();
            rhythm.Judged += OnJudged;
            qte.Result += OnQte;
            battle.Changed += OnBattleChanged;
            battle.Restarted += ResetHype;
            fever.Changed += OnFever;
        }

        private void OnDisable()
        {
            rhythm.Judged -= OnJudged;
            qte.Result -= OnQte;
            battle.Changed -= OnBattleChanged;
            battle.Restarted -= ResetHype;
            fever.Changed -= OnFever;
        }

        private void ResetHype()
        {
            Value = Mathf.Clamp(initialHype, 0, 100);
            streak = 0;
            PerformanceAccentUntil = double.NegativeInfinity;
            lastPhase = battle.Phase;
        }

        private void OnJudged(RhythmJudgment judgment)
        {
            if (battle.IsFinished)
                return;

            if (!rhythm.UsesPerformanceRules) ApplyGrade(judgment.Grade);
        }

        public double PerformanceAccentUntil { get; private set; } = double.NegativeInfinity;

        public void ReactToPerformance(float gain) => Change(gain);

        public void CheerOnSchedule() => Cue?.Invoke(CrowdCue.Cheer);

        public void CelebrateCombo()
        {
            Change(3f);
            Cue?.Invoke(CrowdCue.Cheer);
        }

        public void CelebrateChallenge()
        {
            Change(4f);
            Cue?.Invoke(CrowdCue.Cheer);
        }

        public void AccentPerformance(double position)
        {
            if (position >= PerformanceAccentUntil) PerformanceAccentUntil = position + 0.65d;
        }

        public void ApplyGrade(RhythmGrade grade)
        {
            switch (grade)
            {
                case RhythmGrade.Perfect:
                    Change(perfectGain);
                    break;
                case RhythmGrade.Good:
                    Change(goodGain);
                    break;
                case RhythmGrade.Miss:
                    streak = 0;
                    Change(-missLoss);
                    return;
            }

            if (++streak < streakLength)
                return;
            streak = 0;
            Change(streakGain);
            Cue?.Invoke(CrowdCue.Clap);
        }

        private void OnQte(bool success)
        {
            streak = 0;
            Change(success ? qteSuccessGain : -qteFailureLoss);
            if (success && battle.Phase != BattlePhase.Victory)
                Cue?.Invoke(CrowdCue.Cheer);
        }

        private void OnFever(bool active)
        {
            if (!active || battle.IsFinished)
                return;
            Value = Mathf.Clamp(Mathf.Max(Value, feverFloor), 0, 100);
            Cue?.Invoke(CrowdCue.Fever);
        }

        private void OnBattleChanged()
        {
            if (lastPhase == battle.Phase)
                return;
            lastPhase = battle.Phase;
            if (lastPhase == BattlePhase.SongEnded) Cue?.Invoke(CrowdCue.Finale);
            if (lastPhase != BattlePhase.Victory)
                return;
            Value = 100;
            Cue?.Invoke(CrowdCue.Victory);
        }

        private void Change(float delta) => Value = Mathf.Clamp(Value + delta, 0, 100);
    }
}
