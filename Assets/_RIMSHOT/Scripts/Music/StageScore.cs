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

        [SerializeField, Min(.01f)] private float softMaximumSpeed = 1.4f;
        [SerializeField, Min(.01f)] private float powerMinimumSpeed = 3.5f;
        [SerializeField, Min(.01f)] private float powerMinimumTravel = .16f;
        [SerializeField, Min(0)] private int techniquePoints = 25;
        public int TechniqueBonus { get; private set; }
        public int TechniqueAward => techniquePoints;
        public int RollAlternationAward => rollAlternatePoints;
        public int TechniqueSuccess { get; private set; }
        public NoteTechnique LastTechnique { get; private set; }
        public bool LastTechniqueSucceeded { get; private set; }
        public bool EvaluateTechnique(NoteTechnique kind, DrumHit hit)
        {
            if (kind == NoteTechnique.Normal) return false;
#if !UNITY_EDITOR
            if (hit.SimulatedMotion) return false;
#endif
            if (!hit.MotionValid || float.IsNaN(hit.Speed) || float.IsInfinity(hit.Speed) || hit.Speed < 0f || hit.Speed > 8f) return false;
            return kind == NoteTechnique.Soft ? hit.Speed <= softMaximumSpeed :
                kind == NoteTechnique.Power && hit.Speed >= powerMinimumSpeed &&
                !float.IsNaN(hit.SwingDistance) && hit.SwingDistance >= powerMinimumTravel && hit.SwingDistance <= 1f;
        }

        [SerializeField, Min(0)] private int rollAlternatePoints = 10;
        public int RollHits { get; private set; }
        public int RollAlternations { get; private set; }
        public int RollBonus { get; private set; }
        private DrumHand[] rollHands = Array.Empty<DrumHand>();
        private int[] rollSteps = Array.Empty<int>();

        public int LiftHits { get; private set; }
        public int LiftPairs { get; private set; }
        private LiftGesture liftGesture;
        private int[] liftMasks = Array.Empty<int>();
        private double[] liftFirstHit = Array.Empty<double>();
        public string LiftHint { get; private set; } = "";

        private struct Target
        {
            public double Time;
            public DrumType Instrument;
            public NoteTechnique Technique;
            public int RollId, RollStep;
            public int LiftId;
            public DrumHand RequiredHand;
            public double NextRollTime;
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
        private int skippedTargets;
        private double? authoredBlockStart;
        private bool finished;
        private CrowdHype crowd;
        private int lastRewardBeat;
        private int fillMask;
        private float activeFillStart;
        private int sectionFillStartBonus;
        private int rewardBeatMask;
        private DrumType lastRewardInstrument;
        private int rewardStreak;
        private DrumHand lastRewardHand;
        private double lastPerformanceAccent;
        public int GrooveBonus { get; private set; }
        public int FillBonus { get; private set; }
        public int FillVariety { get; private set; }
        public float? FillEnergy => music.Song.PerformanceBalance is { } balance
            ? (FillBonus - sectionFillStartBonus) / (float)Mathf.Max(1, balance.FillSectionCap) : null;
        public bool UsesSections => music.Song != null && !music.RhythmOnly && music.Song.PerformanceSections.Count != 0;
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

        // Latched at restart so changing settings cannot mix normal and assisted records.
        public bool DemoAssist { get; private set; }
        private bool[] demoMisses = Array.Empty<bool>();
        private readonly System.Random demoRandom = new System.Random();
        private void PrepareAutoDemo()
        {
            demoMisses = new bool[targets.Length];
            if (!DemoAssist) return;
            int count = Math.Min(3, targets.Length);
            for (int j = 0; j < count; j++)
            {
                int lo = j * targets.Length / count, hi = (j + 1) * targets.Length / count;
                int margin = (hi - lo) / 6;
                demoMisses[demoRandom.Next(lo + margin, hi - margin)] = true;
            }
        }
        private void RunAutoDemo(double time)
        {
            while (first < targets.Length && targets[first].Time <= time)
            {
                ref var target = ref targets[first];
                if (target.Resolved) { AdvanceTarget(); continue; }
                bool miss = demoMisses[first];
                target.Resolved = true; target.Hit = !miss;
                RhythmGrade grade;
                if (miss) { Miss++; Combo = 0; grade = RhythmGrade.Miss; }
                else
                {
                    bool perfect = demoRandom.Next(4) != 0;
                    grade = perfect ? RhythmGrade.Perfect : RhythmGrade.Good;
                    if (perfect) Perfect++; else Good++;
                    Combo++; MaxCombo = Mathf.Max(MaxCombo, Combo);
                    float multiplier = 1f + maxComboBonus * Mathf.Clamp01((Combo - 1f) / Mathf.Max(1, comboStep));
                    Score += Mathf.RoundToInt((perfect ? perfectPoints : goodPoints) * multiplier);
                }
                Feedback(grade);
                if (music.Song.TilePlaytest) TileResolved?.Invoke(target.Instrument, grade, 0d);
                AdvanceTarget();
            }
        }
        private double PerfectWindow => DemoAssist ? .180000001d : rhythm.PerfectWindowMs / 1000d + 1e-9;
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int Perfect { get; private set; }
        public int Good { get; private set; }
        public int Miss { get; private set; }
        public int EarlyHits { get; private set; }
        public int LateHits { get; private set; }
        public int CenterHits { get; private set; }
        private double timingOffsetSum;
        public int TimingHitCount => EarlyHits + LateHits + CenterHits;
        public double? AverageTimingMs => TimingHitCount == 0 ? null : timingOffsetSum * 1000d / TimingHitCount;
        public int QteSuccess { get; private set; }
        public int QteAttempts { get; private set; }
        public float PeakFlow { get; private set; }
        public int Count => targets.Length - skippedTargets;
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
            seconds = next - (music.Position - VisualOffset);
            for (var i = first; i < targets.Length && targets[i].Time == next; i++)
                if (!targets[i].Resolved) instruments |= 1 << (int)targets[i].Instrument;
            return true;
        }

        public double FillSecondsLeft => ModeAt(music.Position, out var section) == PerformanceMode.Fill
            ? music.Song.FirstBeatOffset + section.EndBeat * music.BeatLength - music.Position : 0d;

        internal readonly struct TileCue
        {
            public readonly DrumType Instrument;
            public readonly double Seconds;
            public readonly NoteTechnique Technique;
            public readonly double NextSeconds;
            public TileCue(DrumType instrument, double seconds, NoteTechnique technique = NoteTechnique.Normal, double nextSeconds = 0d) { Instrument = instrument; Seconds = seconds; Technique = technique; NextSeconds = nextSeconds; }
        }

        internal int ReadTileCues(TileCue[] buffer, double horizon)
        {
            if (!music.Song.TilePlaytest || (music.State != MusicState.Playing && !music.IsStarting) || finished) return 0;
            var now = music.PreviewPosition - VisualOffset;
            var count = 0;
            for (var i = first; i < targets.Length && count < buffer.Length; i++)
            {
                ref var target = ref targets[i];
                var seconds = target.Time - now;
                if (seconds > horizon) break;
                if (!target.Resolved) buffer[count++] = new TileCue(target.Instrument, seconds, target.Technique, target.NextRollTime - now);
            }
            return count;
        }

        internal event Action<DrumType, RhythmGrade, double> TileResolved;

        public event Action<SongEndReason, bool> Finished;
        public event Action Reset;
        public event Action<DrumHit, NoteTechnique, bool> NotePerformed;

        public void Initialize(MusicManager transport, RhythmManager judge, BossBattle encounter,
            FlowManager meter, QteSequence sequence)
        {
            music = transport;
            rhythm = judge;
            battle = encounter;
            flow = meter;
            qte = sequence;
            crowd = FindFirstObjectByType<CrowdHype>();
            liftGesture = GetComponent<LiftGesture>();
            if (liftGesture == null) liftGesture = gameObject.AddComponent<LiftGesture>();
            if (music.RhythmOnly && GetComponent<SpatialResonance>() == null)
                gameObject.AddComponent<SpatialResonance>().Initialize(this, music);
            rhythm.Judged += OnJudged;
            battle.Restarted += ResetScore;
            battle.Changed += TrackAuthoredBlock;
            flow.ValueChanged += OnFlow;
            qte.Result += OnQte;
            music.Ended += Finish;
            ResetScore();
        }

        private void OnDestroy()
        {
            if (rhythm != null) rhythm.Judged -= OnJudged;
            if (battle != null)
            {
                battle.Restarted -= ResetScore;
                battle.Changed -= TrackAuthoredBlock;
            }
            if (flow != null) flow.ValueChanged -= OnFlow;
            if (qte != null) qte.Result -= OnQte;
            if (music != null) music.Ended -= Finish;
        }

        private void ResetScore()
        {
            var song = music.Song;
            DemoAssist = music.RhythmOnly && PlayerSettings.Get(PlayerSettings.Option.DemoAssist) >= .5f;
            var duration = song == null ? 0d : song.Duration;
            targets = song == null ? Array.Empty<Target>() : song.Notes
                .Select(n => (Time: song.FirstBeatOffset + n.Beat * 60d / song.Bpm, n.Instrument, n.Technique))
                .Where(n => n.Time >= 0d && n.Time < duration &&
                    (!UsesSections || (ModeAt(n.Time - GoodWindow, out _) == PerformanceMode.Challenge &&
                        ModeAt(n.Time + GoodWindow, out _) == PerformanceMode.Challenge)))
                .GroupBy(n => (n.Time, n.Instrument)).Select(g => g.First())
                .OrderBy(n => n.Time)
                .Select(n => new Target { Time = n.Time, Instrument = n.Instrument, Technique = n.Technique is NoteTechnique.Roll or NoteTechnique.Lift ? NoteTechnique.Normal : n.Technique, RollId = -1, LiftId = -1 })
                .ToArray();
            BuildRollTargets(song, duration);
            BuildLiftTargets(song, duration);
            LiftHits = LiftPairs = 0; LiftHint = "";
            liftGesture?.ResetGesture();
            Score = Combo = MaxCombo = Perfect = Good = Miss = QteSuccess = QteAttempts = first = 0;
            EarlyHits = LateHits = CenterHits = 0; timingOffsetSum = 0d;
            RollHits = RollAlternations = RollBonus = 0;
            TechniqueBonus = TechniqueSuccess = 0; LastTechnique = NoteTechnique.Normal; LastTechniqueSucceeded = false;
            skippedTargets = 0;
            authoredBlockStart = null;
            GrooveBonus = FillBonus = FillVariety = fillMask = 0;
            lastRewardBeat = int.MinValue;
            activeFillStart = -1f;
            sectionFillStartBonus = rewardBeatMask = rewardStreak = 0;
            lastRewardInstrument = DrumType.Unassigned;
            lastRewardHand = DrumHand.None;
            lastPerformanceAccent = double.NegativeInfinity;
            PeakFlow = flow.Current;
            LastGrade = null;
            finished = false;
            PrepareAutoDemo();
            RefreshTarget();
            Reset?.Invoke();
        }

        private void BuildRollTargets(SongData song, double duration)
        {
            var count = song != null && song.RhythmOnly ? song.Rolls.Count : 0;
            rollHands = new DrumHand[count]; rollSteps = new int[count];
            Array.Fill(rollSteps, -2);
            var generated = new System.Collections.Generic.List<Target>(targets);
            for (int id = 0; id < count; id++)
            {
                var roll = song.Rolls[id];
                if (!float.IsFinite(roll.StartBeat) || !float.IsFinite(roll.StepBeats) || roll.StartBeat < 0 || roll.StepBeats < .125f ||
                    roll.Hits < 2 || roll.Hits > 64 || roll.Instrument == DrumType.Unassigned || roll.Instrument == DrumType.Kick) continue;
                double start = song.FirstBeatOffset + roll.StartBeat * music.BeatLength;
                double step = roll.StepBeats * music.BeatLength;
                double end = start + (roll.Hits - 1) * step;
                if (start < 0 || end + GoodWindow >= duration || step < 2d * rhythm.PerfectWindowMs / 1000d ||
                    generated.Exists(t => t.RollId >= 0 && t.Time >= start - GoodWindow && t.Time <= end + GoodWindow)) continue;
                // A roll owns its input interval; ordinary notes there cannot compete for a hit.
                generated.RemoveAll(t => t.Time >= start - GoodWindow && t.Time <= end + GoodWindow);
                for (int i = 0; i < roll.Hits; i++)
                    generated.Add(new Target { Time = start + i * step, Instrument = roll.Instrument,
                        Technique = NoteTechnique.Roll, RollId = id, RollStep = i, LiftId = -1,
                        NextRollTime = i + 1 < roll.Hits ? start + (i + 1) * step : -1d });
            }
            targets = generated.OrderBy(t => t.Time).ToArray();
        }

        private void BuildLiftTargets(SongData song, double duration)
        {
            int count = song != null && song.RhythmOnly ? song.Lifts.Count : 0;
            liftMasks = new int[count]; liftFirstHit = new double[count];
            var list = new System.Collections.Generic.List<Target>(targets);
            for (int id = 0; id < count; id++)
            {
                var lift = song.Lifts[id];
                if (!float.IsFinite(lift.Beat) || !float.IsFinite(lift.LeadBeats) || lift.Beat < 0 || lift.LeadBeats < 1 || lift.LeadBeats > 16) continue;
                double time = song.FirstBeatOffset + lift.Beat * music.BeatLength;
                double start = time - lift.LeadBeats * music.BeatLength;
                if (start < 0 || time + GoodWindow >= duration || list.Exists(t => (t.RollId >= 0 || t.LiftId >= 0) && t.Time >= start-GoodWindow && t.Time <= time+GoodWindow)) continue;
                list.RemoveAll(t => t.Time >= start-GoodWindow && t.Time <= time+GoodWindow);
                list.Add(new Target { Time=time, Instrument=DrumType.LeftCrash, Technique=NoteTechnique.Lift, RollId=-1, LiftId=id, RequiredHand=DrumHand.Left });
                list.Add(new Target { Time=time, Instrument=DrumType.Crash, Technique=NoteTechnique.Lift, RollId=-1, LiftId=id, RequiredHand=DrumHand.Right });
            }
            targets = list.OrderBy(t => t.Time).ToArray();
        }

        private void UpdateLiftPreparation()
        {
            if (liftGesture == null) return;
            int id=-1; double target=0;
            if (music.RhythmOnly && !finished)
                for (int i=first; i<targets.Length; i++)
                {
                    var t=targets[i]; if (t.LiftId<0 || t.Resolved) continue;
                    var data=music.Song.Lifts[t.LiftId];
                    if (music.Position >= t.Time-data.LeadBeats*music.BeatLength && music.Position <= t.Time+GoodWindow)
                    {id=t.LiftId; target=t.Time; break;}
                }
            liftGesture.Tick(id,target,music.Position,music.State==MusicState.Playing,GoodWindow);
            LiftHint=id<0 ? "" : liftGesture.Ready ? "준비 완료" : "양손을 정면으로 들어 준비";
            if (liftGesture.Ready && id>=0) LiftHint="준비 완료 · 화살표가 판정선에 닿을 때 양쪽 크래시";
        }

        private double VisualOffset => PlayerSettings.Get(PlayerSettings.Option.VisualTiming) / 1000d;
        private double TimingOffset => PlayerSettings.Get(PlayerSettings.Option.Timing) / 1000d;
        private double GoodWindow => DemoAssist ? .300000001d : rhythm.GoodWindowMs / 1000d + 1e-9;

        private void TrackAuthoredBlock()
        {
            if (battle.Phase == BattlePhase.Qte && battle.AuthoredChallenge != null)
                authoredBlockStart = music.ChallengeAnchor;
            else if (battle.Phase != BattlePhase.Recovery)
                CloseAuthoredBlock();
        }

        private void CloseAuthoredBlock()
        {
            if (authoredBlockStart is not { } start) return;
            authoredBlockStart = null;
            SkipObstructedTargets(start, music.Position);
        }

        private void SkipObstructedTargets(double start, double end)
        {
            for (var i = first; i < targets.Length && targets[i].Time < end; i++)
            {
                ref var note = ref targets[i];
                if (note.Resolved || note.Time < start) continue;
                note.Resolved = true;
                skippedTargets++;
            }
            AdvanceTarget();
        }

        private void LateUpdate()
        {
            UpdateLiftPreparation();
            if (music != null && music.State == MusicState.Playing)
            {
                if (authoredBlockStart is { } start)
                    SkipObstructedTargets(start, music.Position);
                if (DemoAssist) RunAutoDemo(music.Position);
                else Expire(music.Position - TimingOffset);
                if (ModeAt(music.Position, out var section) == PerformanceMode.Fill && activeFillStart != section.StartBeat)
                {
                    BeginFill(section);
                }
            }
        }

        private void OnJudged(RhythmJudgment judgment)
        {
            if (finished || DemoAssist || music.State != MusicState.Playing || qte.IsActive) return;
            var hit = music.SongTimeAt(judgment.Hit.DspTime) - TimingOffset;
            Expire(hit);
            if (UsesSections)
            {
                if (battle.Phase == BattlePhase.Recovery) return;
                var mode = ModeAt(hit, out var section);
                if (music.Song.PerformanceBalance == null && crowd != null && judgment.Hit.Strength >= 0.7f &&
                    judgment.Hit.Instrument is DrumType.Crash or DrumType.LeftCrash)
                    crowd.AccentPerformance(music.Position);
                if (mode != PerformanceMode.Challenge)
                {
                    if (!music.Song.TilePlaytest) RewardPerformance(judgment, hit, mode, section);
                    return;
                }
            }
            var best = -1;
            var distance = double.PositiveInfinity;
            for (var i = 0; i < targets.Length; i++)
            {
                ref var note = ref targets[i];
                if (note.Time < hit - GoodWindow || (music.Song.TilePlaytest && note.Resolved)) continue;
                if (note.Time > hit + GoodWindow) break;
                if (note.Instrument != DrumType.Unassigned && note.Instrument != judgment.Hit.Instrument) continue;
                var difference = Math.Abs(note.Time - hit);
                if (difference >= distance) continue;
                distance = difference;
                best = i;
            }
            // The nearest note owns the input even after it was scored.
            if (best < 0 || targets[best].Resolved) return;
            var perfect = distance <= PerfectWindow;
            targets[best].Resolved = targets[best].Hit = true;
            if (perfect) Perfect++;
            else Good++;
            var timingError = hit - targets[best].Time;
            timingOffsetSum += timingError;
            if (timingError < -.001d) EarlyHits++;
            else if (timingError > .001d) LateHits++;
            else CenterHits++;
            Combo++;
            MaxCombo = Mathf.Max(MaxCombo, Combo);
            var multiplier = 1f + maxComboBonus * Mathf.Clamp01((Combo - 1f) / Mathf.Max(1, comboStep)) +
                (!music.RhythmOnly && music.FeverCueActive ? feverBonus : 0f);
            Score += Mathf.RoundToInt((perfect ? perfectPoints : goodPoints) * multiplier);
            LastTechnique = targets[best].Technique;
            LastTechniqueSucceeded = EvaluateTechnique(LastTechnique, judgment.Hit);
            if (LastTechnique == NoteTechnique.Lift)
            {
                var target = targets[best]; int handBit = target.RequiredHand == DrumHand.Left ? 1 : 2;
                LastTechniqueSucceeded = liftGesture.CanScore(target.LiftId, target.RequiredHand, judgment.Hit);
                if (LastTechniqueSucceeded && (liftMasks[target.LiftId] & handBit) == 0)
                {
                    if (liftMasks[target.LiftId] == 0) liftFirstHit[target.LiftId] = hit;
                    liftMasks[target.LiftId] |= handBit; LiftHits++;
                    if (liftMasks[target.LiftId] == 3 && Math.Abs(hit-liftFirstHit[target.LiftId]) <= .12d) LiftPairs++;
                }
            }
            if (LastTechnique == NoteTechnique.Roll)
            {
                var target = targets[best]; var hand = judgment.Hit.Hand; RollHits++;
                bool alternating = hand != DrumHand.None && rollHands[target.RollId] != DrumHand.None &&
                    hand != rollHands[target.RollId] && rollSteps[target.RollId] == target.RollStep - 1;
                if (alternating) { RollAlternations++; RollBonus += rollAlternatePoints; Score += rollAlternatePoints; }
                rollHands[target.RollId] = hand; rollSteps[target.RollId] = target.RollStep;
                LastTechniqueSucceeded = alternating;
            }
            if (LastTechniqueSucceeded && LastTechnique != NoteTechnique.Roll) { TechniqueSuccess++; TechniqueBonus += techniquePoints; Score += techniquePoints; }
            var grade = perfect ? RhythmGrade.Perfect : RhythmGrade.Good;
            if (UsesSections || music.Song.TilePlaytest)
            {
                if (!music.RhythmOnly) flow.ApplyAdjustment(perfect ? 2f : 0.75f);
                if (crowd != null)
                {
                    crowd.ApplyGrade(grade);
                    if (ModeAt(targets[best].Time, out var section) == PerformanceMode.Challenge &&
                        ChallengeCleared(section))
                        crowd.CelebrateChallenge();
                }
            }
            Feedback(grade);
            if (music.Song.TilePlaytest) TileResolved?.Invoke(judgment.Hit.Instrument, grade, hit - targets[best].Time);
            NotePerformed?.Invoke(judgment.Hit, LastTechnique, LastTechniqueSucceeded);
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
            if (music.Song.PerformanceBalance is { } balance)
            {
                RewardBalanced(judgment.Hit, beat, hit, mode, section, balance);
                return;
            }
            if (beat <= lastRewardBeat) return;
            lastRewardBeat = beat;
            if (mode == PerformanceMode.Fill)
            {
                if (activeFillStart != section.StartBeat)
                {
                    BeginFill(section);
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

        private void BeginFill(PerformanceSection section)
        {
            activeFillStart = section.StartBeat;
            sectionFillStartBonus = FillBonus;
            fillMask = FillVariety = 0;
            if (music.Song.PerformanceBalance != null && battle.Phase == BattlePhase.FreePlay)
                crowd?.ReactToPerformance(3f);
        }

        private void RewardBalanced(DrumHit hit, int beat, double songTime, PerformanceMode mode,
            PerformanceSection section, SongPerformanceBalance balance)
        {
            if (beat < lastRewardBeat) return;
            var instrument = 1 << (int)hit.Instrument;
            var newBeat = beat != lastRewardBeat;
            if (newBeat)
            {
                if (beat - (long)lastRewardBeat > 3)
                {
                    rewardStreak = 0;
                    lastRewardHand = DrumHand.None;
                }
                lastRewardBeat = beat;
                rewardBeatMask = 0;
            }
            else if ((rewardBeatMask & instrument) != 0 || (rewardBeatMask & (rewardBeatMask - 1)) != 0)
                return;

            rewardBeatMask |= instrument;
            var switched = hit.Instrument != lastRewardInstrument;
            var alternating = hit.Hand != DrumHand.None && lastRewardHand != DrumHand.None && hit.Hand != lastRewardHand;
            rewardStreak = switched ? 1 : rewardStreak + 1;
            lastRewardInstrument = hit.Instrument;
            lastRewardHand = hit.Hand;

            var repeat = Mathf.Max(balance.RepeatFloor, 1f / (1f + Mathf.Max(0, rewardStreak - balance.RepeatGrace) * .42f));
            var expressiveness = .85f + hit.Strength * .30f + (alternating ? .10f : 0f);
            var factor = repeat * expressiveness * (newBeat ? 1f : .56f);
            if (mode == PerformanceMode.Fill)
            {
                if (activeFillStart != section.StartBeat) BeginFill(section);
                var varied = (fillMask & instrument) == 0;
                fillMask |= instrument;
                if (varied) FillVariety++;
                var capacity = Mathf.Max(0, Mathf.Min(balance.FillCap - FillBonus,
                    balance.FillSectionCap - (FillBonus - sectionFillStartBonus)));
                var points = Mathf.Min(capacity, Mathf.RoundToInt((varied ? 11f : 4f) * factor));
                FillBonus += points;
                Score += points;
                flow.ApplyAdjustment((balance.FillFlow + (varied ? balance.VarietyFlow : 0f)) * factor);
                if (crowd != null)
                {
                    crowd.ReactToPerformance((varied ? 1.7f : .38f) * factor);
                    if (varied && FillVariety == 3) crowd.AccentPerformance(music.Position);
                }
            }
            else
            {
                var points = Mathf.Min(Mathf.Max(0, balance.GrooveCap - GrooveBonus),
                    Mathf.RoundToInt((switched ? 2.4f : 1.6f) * factor));
                GrooveBonus += points;
                Score += points;
                flow.ApplyAdjustment((balance.GrooveFlow + (switched ? balance.VarietyFlow * .4f : 0f)) * factor);
                if (crowd != null) crowd.ReactToPerformance((switched ? .62f : .23f) * factor);
            }

            if (crowd != null && mode == PerformanceMode.Fill && hit.Strength >= .78f &&
                hit.Instrument is DrumType.Crash or DrumType.LeftCrash && songTime - lastPerformanceAccent >= 1.2d)
            {
                lastPerformanceAccent = songTime;
                crowd.AccentPerformance(music.Position);
            }
        }

        private void Expire(double time)
        {
            while (first < targets.Length && targets[first].Time + GoodWindow < time)
            {
                if (!targets[first].Resolved)
                {
                    targets[first].Resolved = true;
                    Miss++;
                    if (!DemoAssist) Combo = 0;
                    if (UsesSections && !finished)
                    {
                        flow.ApplyAdjustment(-2f);
                        if (crowd != null) crowd.ApplyGrade(RhythmGrade.Miss);
                    }
                    LastTechnique = targets[first].Technique; LastTechniqueSucceeded = false;
                    if (targets[first].RollId >= 0) { rollHands[targets[first].RollId] = DrumHand.None; rollSteps[targets[first].RollId] = -2; }
                    Feedback(RhythmGrade.Miss);
                    if (!finished && music.Song.TilePlaytest) TileResolved?.Invoke(targets[first].Instrument, RhythmGrade.Miss, 0d);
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
            if (finished || music.RhythmOnly || music.State != MusicState.Playing) return;
            QteAttempts++;
            if (!success) return;
            QteSuccess++;
            Score += qtePoints;
        }

        private void Finish(SongEndReason reason)
        {
            if (finished) return;
            CloseAuthoredBlock();
            finished = true;
            if (DemoAssist) RunAutoDemo(double.PositiveInfinity);
            Expire(double.PositiveInfinity);
            Finished?.Invoke(reason, SongRecords.SaveBest(music.Song, this));
        }
    }
}
