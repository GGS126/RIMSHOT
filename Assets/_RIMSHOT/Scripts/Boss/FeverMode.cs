using System;
using UnityEngine;

namespace Rimshot
{
    public sealed class FeverMode : MonoBehaviour
    {
        [SerializeField] private MusicManager music;
        [SerializeField] private BossBattle battle;
        [SerializeField] private FlowManager flow;
        [SerializeField] private bool triggerOnFlow = true;
        [SerializeField] private bool triggerOnTimeline = true;
        [SerializeField] private bool endOnTimeline = true;
        [SerializeField, Range(0.01f, 1f)] private float flowThreshold = 0.9f;
        [SerializeField, Min(0.1f)] private float duration = 8f;
        [SerializeField, Range(0f, 0.25f)] private float counterBonus;
        [SerializeField, Range(0f, 1f)] private float effectIntensity = 0.7f;

        private double expiresAt;
        private bool wasAboveThreshold;
        private bool blockedAtPosition;
        private double lastTimelineEnd;

        public bool IsActive { get; private set; }
        public float EffectIntensity => effectIntensity;
        public float ActiveIntensity => IsActive ? effectIntensity : 0f;
        public float CounterBonus => IsActive ? counterBonus : 0f;
        public double Remaining => IsActive ? Math.Max(0d, expiresAt - music.Position) : 0d;
        public event Action<bool> Changed;

        private void OnEnable()
        {
            if (music == null || battle == null || flow == null)
                return;
            music.EventFired += OnCue;
            music.Ended += OnSongEnded;
            battle.Changed += OnBattleChanged;
            battle.Restarted += ResetFever;
            flow.ValueChanged += OnFlowChanged;
            ResetFever();
        }

        private void OnDisable()
        {
            if (music != null)
            {
                music.EventFired -= OnCue;
                music.Ended -= OnSongEnded;
            }
            if (battle != null)
            {
                battle.Changed -= OnBattleChanged;
                battle.Restarted -= ResetFever;
            }
            if (flow != null)
                flow.ValueChanged -= OnFlowChanged;
            StopFever(false);
        }

        public bool TryActivate()
        {
            if (!isActiveAndEnabled || IsActive || music == null || battle == null ||
                battle.IsFinished || music.State != MusicState.Playing ||
                (blockedAtPosition && music.Position == lastTimelineEnd))
                return false;

            expiresAt = music.Position + Math.Max(0.1f, duration);
            IsActive = true;
            Changed?.Invoke(true);
            return true;
        }

        public void AdvanceTo(double songPosition)
        {
            if (IsActive && songPosition >= expiresAt)
                StopFever();
        }

        private void OnFlowChanged(float _)
        {
            var above = flow.Normalized >= flowThreshold;
            if (above && !wasAboveThreshold && triggerOnFlow)
                TryActivate();
            wasAboveThreshold = above;
        }

        private void OnCue(SongEventType cue)
        {
            if (cue == SongEventType.FeverEnd && endOnTimeline)
            {
                blockedAtPosition = true;
                lastTimelineEnd = music.Position;
                StopFever();
            }
            else if (cue == SongEventType.FeverStart && triggerOnTimeline)
                TryActivate();
        }

        private void OnSongEnded(SongEndReason _) => StopFever();

        private void OnBattleChanged()
        {
            if (battle.IsFinished)
                StopFever();
        }

        private void ResetFever()
        {
            blockedAtPosition = false;
            wasAboveThreshold = flow.Normalized >= flowThreshold;
            StopFever();
        }

        private void StopFever(bool notify = true)
        {
            if (!IsActive)
                return;
            IsActive = false;
            if (notify)
                Changed?.Invoke(false);
        }
    }
}
