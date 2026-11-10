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
        }

        private Target[] targets = Array.Empty<Target>();
        private MusicManager music;
        private RhythmManager rhythm;
        private BossBattle battle;
        private FlowManager flow;
        private QteSequence qte;
        private int first;
        private bool finished;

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
                .Where(n => n.Time >= 0d && n.Time < duration)
                .Distinct()
                .OrderBy(n => n.Time)
                .Select(n => new Target { Time = n.Time, Instrument = n.Instrument })
                .ToArray();
            Score = Combo = MaxCombo = Perfect = Good = Miss = QteSuccess = QteAttempts = first = 0;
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
                Expire(music.Position - TimingOffset);
        }

        private void OnJudged(RhythmJudgment judgment)
        {
            if (finished || music.State != MusicState.Playing || qte.IsActive) return;
            var hit = music.SongTimeAt(judgment.Hit.DspTime) - TimingOffset;
            Expire(hit);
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
            targets[best].Resolved = true;
            if (perfect) Perfect++;
            else Good++;
            Combo++;
            MaxCombo = Mathf.Max(MaxCombo, Combo);
            var multiplier = 1f + maxComboBonus * Mathf.Clamp01((Combo - 1f) / Mathf.Max(1, comboStep)) +
                (music.FeverCueActive ? feverBonus : 0f);
            Score += Mathf.RoundToInt((perfect ? perfectPoints : goodPoints) * multiplier);
            Feedback(perfect ? RhythmGrade.Perfect : RhythmGrade.Good);
            AdvanceTarget();
            RefreshTarget();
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
