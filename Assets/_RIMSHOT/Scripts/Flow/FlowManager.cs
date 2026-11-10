using System;
using UnityEngine;

namespace Rimshot
{
    [DefaultExecutionOrder(-50)]
    public sealed class FlowManager : MonoBehaviour
    {
        [SerializeField] private RhythmManager rhythm;
        [SerializeField, Range(0f, 100f)] private float minimum = 0f;
        [SerializeField, Range(0f, 100f)] private float maximum = 100f;
        [SerializeField, Range(0f, 100f)] private float startingFlow = 50f;
        [SerializeField, Min(0f)] private float perfectGain = 3f;
        [SerializeField, Min(0f)] private float goodGain = 1f;
        [SerializeField, Min(0f)] private float missLoss = 4f;
        [SerializeField, Min(0f)] private float idleDelaySeconds = 2f;
        [SerializeField, Min(0f)] private float idleLossPerSecond = 5f;

        private double current;
        private double idleSeconds;
        private double? previousTime;
        private bool appPaused;
        private bool hasFocus;
        private bool rhythmActive = true;
        private bool transportPaused;

        public event Action<float> ValueChanged;
        public event Action<bool> DecayChanged;
        public float Current => (float)current;
        public float Normalized => Mathf.InverseLerp(minimum, maximum, Current);
        public bool IsDecaying { get; private set; }

        private bool IsSuspended => transportPaused || !rhythmActive || appPaused || !hasFocus || Time.timeScale <= 0f;

        private void Awake() => current = Mathf.Clamp(startingFlow, minimum, maximum);

        private void OnEnable()
        {
            hasFocus = Application.isFocused;
            if (rhythm != null)
                rhythm.Judged += OnJudged;
        }

        private void OnDisable()
        {
            if (rhythm != null)
                rhythm.Judged -= OnJudged;
            SuspendClock();
        }

        private void OnValidate()
        {
            maximum = Mathf.Max(minimum, maximum);
            startingFlow = Mathf.Clamp(startingFlow, minimum, maximum);
        }

        public void SetRhythmActive(bool active)
        {
            if (rhythmActive == active)
                return;

            rhythmActive = active;
            if (active)
                idleSeconds = 0d;
            SuspendClock();
        }

        public void SetTransportPaused(bool paused)
        {
            if (transportPaused == paused)
                return;
            transportPaused = paused;
            SuspendClock();
        }

        public void ApplyAdjustment(float delta) => SetValue(current + delta);

        public void ResetFlow()
        {
            idleSeconds = 0d;
            SuspendClock();
            SetValue(startingFlow);
        }

        private void Update() => Advance(Time.unscaledTimeAsDouble);

        private void Advance(double now)
        {
            if (IsSuspended)
            {
                SuspendClock();
                return;
            }

            var elapsed = previousTime.HasValue ? Math.Max(0d, now - previousTime.Value) : 0d;
            previousTime = now;
            var previousIdle = idleSeconds;
            idleSeconds += elapsed;

            // 유예 시간을 넘은 구간만 차감해 프레임 간격이 달라도 같은 결과를 낸다.
            var decaySeconds = Math.Max(0d, idleSeconds - idleDelaySeconds)
                - Math.Max(0d, previousIdle - idleDelaySeconds);
            SetValue(current - decaySeconds * idleLossPerSecond);
            SetDecaying(idleSeconds >= idleDelaySeconds && idleLossPerSecond > 0f && current > minimum);
        }

        private void OnJudged(RhythmJudgment judgment)
        {
            if (IsSuspended)
                return;

            Advance(Time.unscaledTimeAsDouble);
            idleSeconds = 0d;
            SetDecaying(false);
            if (rhythm.UsesPerformanceRules) return;
            var delta = judgment.Grade switch
            {
                RhythmGrade.Perfect => perfectGain,
                RhythmGrade.Good => goodGain,
                _ => -missLoss
            };
            SetValue(current + delta);
        }

        private void SetValue(double value)
        {
            var old = Current;
            current = Math.Clamp(value, minimum, maximum);
            if (Current != old)
                ValueChanged?.Invoke(Current);
        }

        private void SetDecaying(bool value)
        {
            if (IsDecaying == value)
                return;
            IsDecaying = value;
            DecayChanged?.Invoke(value);
        }

        private void OnApplicationPause(bool paused)
        {
            appPaused = paused;
            SuspendClock();
        }

        private void OnApplicationFocus(bool focused)
        {
            hasFocus = focused;
            SuspendClock();
        }

        private void SuspendClock()
        {
            // 중단 전 경과 시간은 유지하고, 복귀 후 첫 샘플에서 기준 시각만 잡는다.
            previousTime = null;
            SetDecaying(false);
        }
    }
}
