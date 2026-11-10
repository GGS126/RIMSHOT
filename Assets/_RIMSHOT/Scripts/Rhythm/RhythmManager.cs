using System;
using UnityEngine;

namespace Rimshot
{
    public enum RhythmGrade { Perfect, Good, Miss }

    public readonly struct RhythmJudgment
    {
        public RhythmJudgment(DrumHit hit, long beatIndex, double offsetMilliseconds, RhythmGrade grade)
        {
            Hit = hit;
            BeatIndex = beatIndex;
            OffsetMilliseconds = offsetMilliseconds;
            Grade = grade;
        }

        public DrumHit Hit { get; }
        public long BeatIndex { get; }
        // 음수는 박자보다 이른 타격, 양수는 늦은 타격이다.
        public double OffsetMilliseconds { get; }
        public RhythmGrade Grade { get; }
    }

    public sealed class RhythmManager : MonoBehaviour
    {
        public bool UsesPerformanceRules { get; internal set; }
        [SerializeField, Min(1f)] private float bpm = 120f;
        [SerializeField, Min(0f)] private float perfectWindowMs = 70f;
        [SerializeField, Min(0f)] private float goodWindowMs = 150f;
        [SerializeField] private DrumPad[] pads;

        public event Action<RhythmJudgment> Judged;
        private float? songBpm;
        private double songStart;
        private double songEnd;
        private bool songWindowOpen;
        public float PerfectWindowMs => perfectWindowMs;
        public float GoodWindowMs => Mathf.Max(perfectWindowMs, goodWindowMs);
        public float Bpm => Mathf.Max(1f, songBpm ?? bpm);
        public bool BeatGuideRunning => !songBpm.HasValue || songWindowOpen;
        public double BeatInterval => 60d / Bpm;
        public double BeatZeroDspTime { get; private set; }

        private void Awake() => SetBeatOrigin(AudioSettings.dspTime);

        private void OnEnable()
        {
            if (pads == null)
                return;
            foreach (var pad in pads)
            {
                if (pad != null)
                {
                    pad.Hit -= OnDrumHit;
                    pad.Hit += OnDrumHit;
                }
            }
        }

        private void OnDisable()
        {
            if (pads == null)
                return;
            foreach (var pad in pads)
                if (pad != null)
                    pad.Hit -= OnDrumHit;
        }

        private void OnValidate() => goodWindowMs = Mathf.Max(perfectWindowMs, goodWindowMs);

        // 이후 음악을 PlayScheduled로 시작할 때 첫 기준 박자의 DSP 시각을 전달할 수 있다.
        public void SetBeatOrigin(double firstBeatDspTime) => BeatZeroDspTime = firstBeatDspTime;

        public void SetSongClock(float tempo, double firstBeatDspTime)
        {
            songBpm = tempo;
            SetBeatOrigin(firstBeatDspTime);
        }

        public void SetSongJudgmentWindow(bool open, double start, double end)
        {
            songWindowOpen = open;
            songStart = start;
            songEnd = end;
        }

        public void ClearSongClock()
        {
            songBpm = null;
            SetBeatOrigin(AudioSettings.dspTime);
        }

        public double GetBeatPosition(double dspTime) => (dspTime - BeatZeroDspTime) / BeatInterval;

        public RhythmJudgment Evaluate(DrumHit hit)
        {
            var judgedTime = hit.DspTime - PlayerSettings.Get(PlayerSettings.Option.Timing) / 1000d;
            var beatIndex = (long)Math.Floor(GetBeatPosition(judgedTime) + 0.5d);
            var offset = (judgedTime - (BeatZeroDspTime + beatIndex * BeatInterval)) * 1000d;
            var absoluteOffset = Math.Abs(offset);
            // 초 단위 double 연산의 경계값 반올림 오차만 허용한다.
            const double toleranceMs = 1e-6;
            var grade = absoluteOffset <= perfectWindowMs + toleranceMs ? RhythmGrade.Perfect
                : absoluteOffset <= Math.Max(perfectWindowMs, goodWindowMs) + toleranceMs ? RhythmGrade.Good
                : RhythmGrade.Miss;
            return new RhythmJudgment(hit, beatIndex, offset, grade);
        }

        public bool JudgmentsEnabled { get; private set; } = true;

        public void SetJudgmentsEnabled(bool enabled) => JudgmentsEnabled = enabled;

        private void OnDrumHit(DrumHit hit)
        {
            if (JudgmentsEnabled && (!songBpm.HasValue ||
                (songWindowOpen && hit.DspTime >= songStart && hit.DspTime < songEnd)))
                Judged?.Invoke(Evaluate(hit));
        }
    }
}
