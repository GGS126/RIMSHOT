using System;
using System.Linq;
using UnityEngine;

namespace Rimshot
{
    public sealed class StageScore : MonoBehaviour
    {
        [SerializeField, Min(0)] private int perfectPoints = 100;
        [SerializeField, Min(0)] private int goodPoints = 60;
        [SerializeField, Min(0)] private int qtePoints = 300;
        [SerializeField, Min(1)] private int comboStep = 10;
        [SerializeField, Range(0f, 1f)] private float maxComboBonus = 0.10f;
        [SerializeField, Range(0f, 1f)] private float feverBonus = 0.25f;
        [SerializeField, Range(0f, 1f)] private float rankS = .95f;
        [SerializeField, Range(0f, 1f)] private float rankA = .85f;
        [SerializeField, Range(0f, 1f)] private float rankB = .70f;
        [SerializeField, Range(0f, 1f)] private float rankC = .50f;

        private struct Target
        {
            public double Time;
            public DrumType Instrument;
            public bool Resolved;
            public bool Hit;
        }

        private Target[] targets = Array.Empty<Target>();
        private MusicManager music;
        private RhythmManager rhythm;
        private BossBattle battle;
        private FlowManager flow;
        private QteSequence qte;
        private int first;
        private bool finished;
        private CrowdHype crowd;
        private int lastRewardBeat;
        private int fillMask;
        private float activeFillStart;
        public int GrooveBonus { get; private set; }
        public int FillBonus { get; private set; }
        public int FillVariety { get; private set; }
        public bool UsesSections => music.Song != null && music.Song.PerformanceSections.Count != 0;
        public PerformanceMode Mode => qte.IsActive || battle.Phase == BattlePhase.Recovery
            ? PerformanceMode.BossQte : ModeAt(music.Position, out _);

        public double? ChallengeLead
        {
            get
            {
                if (!UsesSections) return null;
                foreach (var section in music.Song.PerformanceSections)
                {
                    if (section.Mode != PerformanceMode.Challenge) continue;
                    var lead = music.Song.FirstBeatOffset + section.StartBeat * music.BeatLength - music.Position;
                    if (lead > 0d && lead <= music.BeatLength * 4d) return lead;
                }
                return null;
            }
        }

        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int Perfect { get; private set; }
        public int Good { get; private set; }
        public int Miss { get; private set; }
        public int QteSuccess { get; private set; }
        public int QteAttempts { get; private set; }
        public float PeakFlow { get; private set; }
        public int Count => targets.Length;
        public float? Accuracy => Count == 0 ? null : (Perfect + .6f * Good) / Count;
        public string Rank => Accuracy is not { } a ? "—" : a >= rankS ? "S" :
            a >= rankA ? "A" : a >= rankB ? "B" : a >= rankC ? "C" : "D";
        public RhythmGrade? LastGrade { get; private set; }
        public float JudgmentUntil { get; private set; }
        public double? NextTime => first < targets.Length ? targets[first].Time : null;
        public string TargetLabel { get; private set; }
        public bool TryGetChartCue(out double seconds, out int instruments)
        {
            seconds = 0;
            instruments = 0;
            if (music.State != MusicState.Playing || Mode == PerformanceMode.BossQte || NextTime is not { } next)
                return false;
            if (UsesSections)
            {
                if (ModeAt(music.Position, out var current) != PerformanceMode.Challenge ||
                    ModeAt(next, out var upcoming) != PerformanceMode.Challenge || current.StartBeat != upcoming.StartBeat)
                    return false;
            }
            seconds = next - (music.Position - TimingOffset);
            for (var i = first; i < targets.Length && targets[i].Time == next; i++)
                if (!targets[i].Resolved) instruments |= 1 << (int)targets[i].Instrument;
            return true;
        }

        public double FillSecondsLeft => ModeAt(music.Position, out var section) == PerformanceMode.Fill
            ? music.Song.FirstBeatOffset + section.EndBeat * music.BeatLength - music.Position : 0d;

        public event Action<SongEndReason, bool> Finished;
        public event Action Reset;

        public void Initialize(MusicManager transport, RhythmManager judge, BossBattle encounter,
            FlowManager meter, QteSequence sequence)
        {
            music = transport;
            rhythm = judge;
            battle = encounter;
            flow = meter;
            qte = sequence;
            crowd = FindFirstObjectByType<CrowdHype>();
            rhythm.Judged += OnJudged;
            battle.Restarted += ResetScore;
            flow.ValueChanged += OnFlow;
            qte.Result += OnQte;
            music.Ended += Finish;
            ResetScore();
        }

        private void OnDestroy()
        {
            if (rhythm != null) rhythm.Judged -= OnJudged;
            if (battle != null) battle.Restarted -= ResetScore;
            if (flow != null) flow.ValueChanged -= OnFlow;
            if (qte != null) qte.Result -= OnQte;
            if (music != null) music.Ended -= Finish;
        }

        private void ResetScore()
        {
            var song = music.Song;
            var duration = song == null ? 0d : song.Duration;
            targets = song == null ? Array.Empty<Target>() : song.Notes
                .Select(n => (Time: song.FirstBeatOffset + n.Beat * 60d / song.Bpm, n.Instrument))
                .Where(n => n.Time >= 0d && n.Time < duration &&
                    (!UsesSections || (ModeAt(n.Time - GoodWindow, out _) == PerformanceMode.Challenge &&
                        ModeAt(n.Time + GoodWindow, out _) == PerformanceMode.Challenge)))
                .Distinct()
                .OrderBy(n => n.Time)
                .Select(n => new Target { Time = n.Time, Instrument = n.Instrument })
                .ToArray();
            Score = Combo = MaxCombo = Perfect = Good = Miss = QteSuccess = QteAttempts = first = 0;
            GrooveBonus = FillBonus = FillVariety = fillMask = 0;
            lastRewardBeat = int.MinValue;
            activeFillStart = -1f;
            PeakFlow = flow.Current;
            LastGrade = null;
            finished = false;
            RefreshTarget();
            Reset?.Invoke();
        }

        private double TimingOffset => PlayerSettings.Get(PlayerSettings.Option.Timing) / 1000d;
        private double GoodWindow => rhythm.GoodWindowMs / 1000d + 1e-9;

        private void LateUpdate()
        {
            if (music != null && music.State == MusicState.Playing)
            {
                Expire(music.Position - TimingOffset);
                if (ModeAt(music.Position, out var section) == PerformanceMode.Fill && activeFillStart != section.StartBeat)
                {
                    activeFillStart = section.StartBeat;
                    fillMask = FillVariety = 0;
                }
            }
        }

        private void OnJudged(RhythmJudgment judgment)
        {
            if (finished || music.State != MusicState.Playing || qte.IsActive) return;
            var hit = music.SongTimeAt(judgment.Hit.DspTime) - TimingOffset;
            Expire(hit);
            if (UsesSections)
            {
                if (battle.Phase == BattlePhase.Recovery) return;
                var mode = ModeAt(hit, out var section);
                if (crowd != null && judgment.Hit.Strength >= 0.7f &&
                    judgment.Hit.Instrument is DrumType.Crash or DrumType.LeftCrash)
                    crowd.AccentPerformance(music.Position);
                if (mode != PerformanceMode.Challenge)
                {
                    RewardPerformance(judgment, hit, mode, section);
                    return;
                }
            }
            var best = -1;
            var distance = double.PositiveInfinity;
            for (var i = 0; i < targets.Length; i++)
            {
                ref var note = ref targets[i];
                if (note.Time < hit - GoodWindow) continue;
                if (note.Time > hit + GoodWindow) break;
                if (note.Instrument != DrumType.Unassigned && note.Instrument != judgment.Hit.Instrument) continue;
                var difference = Math.Abs(note.Time - hit);
                if (difference >= distance) continue;
                distance = difference;
                best = i;
            }
            // The nearest note owns the input even after it was scored.
            if (best < 0 || targets[best].Resolved) return;
            var perfect = distance <= rhythm.PerfectWindowMs / 1000d + 1e-9;
            targets[best].Resolved = targets[best].Hit = true;
            if (perfect) Perfect++;
            else Good++;
            Combo++;
            MaxCombo = Mathf.Max(MaxCombo, Combo);
            var multiplier = 1f + maxComboBonus * Mathf.Clamp01((Combo - 1f) / Mathf.Max(1, comboStep)) +
                (music.FeverCueActive ? feverBonus : 0f);
            Score += Mathf.RoundToInt((perfect ? perfectPoints : goodPoints) * multiplier);
            var grade = perfect ? RhythmGrade.Perfect : RhythmGrade.Good;
            if (UsesSections)
            {
                flow.ApplyAdjustment(perfect ? 2f : 0.75f);
                if (crowd != null)
                {
                    crowd.ApplyGrade(grade);
                    if (ModeAt(targets[best].Time, out var section) == PerformanceMode.Challenge &&
                        ChallengeCleared(section))
                        crowd.CelebrateChallenge();
                }
            }
            Feedback(grade);
            AdvanceTarget();
            RefreshTarget();
        }

        private bool ChallengeCleared(PerformanceSection section)
        {
            var start = music.Song.FirstBeatOffset + section.StartBeat * music.BeatLength;
            var end = music.Song.FirstBeatOffset + section.EndBeat * music.BeatLength;
            foreach (var target in targets)
            {
                if (target.Time >= end) break;
                if (target.Time >= start && !target.Hit) return false;
            }
            return true;
        }

        private PerformanceMode ModeAt(double time, out PerformanceSection active)
        {
            if (UsesSections)
            {
                var beat = (time - music.Song.FirstBeatOffset) / music.BeatLength;
                foreach (var section in music.Song.PerformanceSections)
                {
                    if (beat < section.StartBeat || beat >= section.EndBeat) continue;
                    active = section;
                    return section.Mode;
                }
            }
            active = default;
            return PerformanceMode.Groove;
        }

        private void RewardPerformance(RhythmJudgment judgment, double hit, PerformanceMode mode, PerformanceSection section)
        {
            var beat = (int)Math.Floor((hit - music.Song.FirstBeatOffset) / music.BeatLength);
            if (beat <= lastRewardBeat) return;
            lastRewardBeat = beat;
            if (mode == PerformanceMode.Fill)
            {
                if (activeFillStart != section.StartBeat)
                {
                    activeFillStart = section.StartBeat;
                    fillMask = FillVariety = 0;
                }
                var instrument = 1 << (int)judgment.Hit.Instrument;
                var varied = (fillMask & instrument) == 0;
                fillMask |= instrument;
                if (varied) FillVariety++;
                var points = Mathf.Min(varied ? 15 : 3, 300 - FillBonus);
                FillBonus += points;
                Score += points;
                flow.ApplyAdjustment(varied ? 0.8f : 0.15f);
                if (crowd != null)
                {
                    crowd.ReactToPerformance(varied ? 2.2f : 0.25f);
                    if (varied && FillVariety == 3) crowd.AccentPerformance(music.Position);
                }
                return;
            }
            var inTime = judgment.Grade != RhythmGrade.Miss;
            var groovePoints = Mathf.Min(inTime ? 3 : 1, 240 - GrooveBonus);
            GrooveBonus += groovePoints;
            Score += groovePoints;
            flow.ApplyAdjustment(inTime ? 0.35f : 0.1f);
            if (crowd != null) crowd.ReactToPerformance(inTime ? 0.6f : 0.15f);
        }

        private void Expire(double time)
        {
            while (first < targets.Length && targets[first].Time + GoodWindow < time)
            {
                if (!targets[first].Resolved)
                {
                    targets[first].Resolved = true;
                    Miss++;
                    Combo = 0;
                    if (UsesSections && !finished)
                    {
                        flow.ApplyAdjustment(-2f);
                        if (crowd != null) crowd.ApplyGrade(RhythmGrade.Miss);
                    }
                    Feedback(RhythmGrade.Miss);
                }
                AdvanceTarget();
            }
        }

        private void AdvanceTarget()
        {
            var previous = first;
            while (first < targets.Length && targets[first].Resolved) first++;
            if (previous != first) RefreshTarget();
        }

        private void RefreshTarget()
        {
            TargetLabel = "";
            for (var i = first; i < targets.Length && targets[i].Time == targets[first].Time; i++)
            {
                if (targets[i].Resolved) continue;
                if (TargetLabel.Length != 0) TargetLabel += " + ";
                TargetLabel += targets[i].Instrument == DrumType.Unassigned ? "자유 악기" : DrumPresentation.Label(targets[i].Instrument);
            }
        }

        private void Feedback(RhythmGrade grade)
        {
            LastGrade = grade;
            JudgmentUntil = Time.unscaledTime + .65f;
        }

        private void OnFlow(float value) => PeakFlow = Mathf.Max(PeakFlow, value);

        private void OnQte(bool success)
        {
            if (finished || music.State != MusicState.Playing) return;
            QteAttempts++;
            if (!success) return;
            QteSuccess++;
            Score += qtePoints;
        }

        private void Finish(SongEndReason reason)
        {
            if (finished) return;
            finished = true;
            Expire(double.PositiveInfinity);
            Finished?.Invoke(reason, SongRecords.SaveBest(music.Song, this));
        }
    }
}
