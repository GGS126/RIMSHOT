using System;
using UnityEngine;

namespace Rimshot
{
    public enum SongEventType { BossAttack, Qte, FeverStart, FeverEnd, SongEnd }
    public enum TileVariant { Original, IntegratedHud, DrumLane, ClosingOutline, LargeJudgment, CentralFalling, DepthApproach }
    public enum SongTimeUnit { Seconds, Beats }

    public enum SongChallengeKind { Sequence, BeatCounter, ChargeBlock, DualCrash }

    [Serializable]
    public sealed class SongChallenge
    {
        public SongChallengeKind Kind;
        public SongNote[] Notes;
        [Min(.25f)] public float DurationBeats = 4f;
        public DrumType RollInstrument = DrumType.Snare;
        [Min(1)] public int RollHits = 8;
        [Min(.01f)] public float CrashSeparation = .09f;
    }

    [Serializable]
    public struct SongEvent
    {
        [SerializeField] private SongEventType type;
        [SerializeField] private SongTimeUnit unit;
        [SerializeField, Min(0f)] private float position;

        [SerializeField, Min(0)] private int qtePattern;

        public SongEventType Type => type;
        public int QtePattern => qtePattern;

        public double Seconds(float bpm, double firstBeatOffset) => unit == SongTimeUnit.Beats
            ? firstBeatOffset + position * (60d / bpm)
            : position;
    }

    public enum PerformanceMode { Groove, Challenge, Fill, BossQte }

    [Serializable]
    public struct PerformanceSection
    {
        [Min(0f)] public float StartBeat;
        [Min(0f)] public float EndBeat;
        public PerformanceMode Mode;
    }

    public enum NoteTechnique { Normal, Soft, Power, Roll, Lift }

    [Serializable]
    public struct SongNote
    {
        [SerializeField, Min(0f)] private float beat;
        [SerializeField] private DrumType instrument;
        [SerializeField] private NoteTechnique technique;
        public NoteTechnique Technique => technique;
        public float Beat => beat;
        public DrumType Instrument => instrument;
    }

    [Serializable]
    public struct SongBossSettings
    {
        [Min(1)] public int BossHp;
        [Min(1)] public int PlayerHp;
        [Min(1)] public int CounterDamage;
        [Min(1)] public int AttackDamage;
        [Min(0.1f)] public float QteSeconds;
    }

    [Serializable]
    public sealed class SongPerformanceBalance
    {
        [Min(1)] public int RepeatGrace = 2;
        [Range(.1f, 1f)] public float RepeatFloor = .36f;
        [Min(0f)] public float GrooveFlow = .28f;
        [Min(0f)] public float FillFlow = .58f;
        [Min(0f)] public float VarietyFlow = .36f;
        [Min(0)] public int GrooveCap = 200;
        [Min(0)] public int FillCap = 300;
        [Min(0)] public int FillSectionCap = 85;
        [Range(0f, 1f)] public float FeverThreshold = .86f;
        [Range(0f, 1f)] public float TimelineFeverThreshold = .65f;
        [Min(.1f)] public float FeverDuration = 8f;
        [Min(0f)] public float FeverCooldown = 30f;
    }

    [Serializable]
    public struct SongRoll
    {
        [Min(0)] public float StartBeat;
        [Min(.125f)] public float StepBeats;
        [Range(2, 64)] public int Hits;
        public DrumType Instrument;
    }

    [Serializable]
    public struct SongLift
    {
        [Min(0)] public float Beat;
        [Min(1)] public float LeadBeats;
    }

    [CreateAssetMenu(menuName = "RIMSHOT/Song Data")]
    public sealed class SongData : ScriptableObject
    {
        [SerializeField] private string title = "Untitled";
        [SerializeField] private AudioClip clip;
        [SerializeField, Min(1f)] private float bpm = 120f;
        [SerializeField, Min(0f)] private float firstBeatOffset;
        [SerializeField] private SongEvent[] timeline;
        [SerializeField] private string recordId;
        [SerializeField] private string difficulty = "NORMAL";
        [SerializeField] private SongNote[] notes;
        [SerializeField] private SongLift[] lifts;
        public System.Collections.Generic.IReadOnlyList<SongLift> Lifts => lifts ?? Array.Empty<SongLift>();
        [SerializeField] private SongRoll[] rolls;
        public System.Collections.Generic.IReadOnlyList<SongRoll> Rolls => rolls ?? Array.Empty<SongRoll>();
        [SerializeField] private bool overrideBoss;
        [SerializeField] private SongBossSettings bossSettings;

        [SerializeField] private PerformanceSection[] performanceSections;
        [SerializeField] private bool tilePlaytest;
        public bool TilePlaytest => tilePlaytest;
        [SerializeField] private bool rhythmOnly;
        [SerializeField] private bool presentationAssist;
        public bool PresentationAssist => presentationAssist;
        public bool RhythmOnly => rhythmOnly;
        [SerializeField] private bool symbolNotes;
        public bool SymbolNotes => symbolNotes;
        [SerializeField] private TileVariant tileVariant;
        public TileVariant GuideVariant => tileVariant;
        [SerializeField] private bool focusNextDrum;
        public bool FocusNextDrum => focusNextDrum;
        [SerializeField, Range(-12f, 6f)] private float musicGainDb;
        [SerializeField, Range(1000f, 22000f)] private float tileMixCutoffHz = 4200f;
        public float MusicGain => Mathf.Pow(10f, musicGainDb / 20f);
        public float TileMixCutoffHz => tileMixCutoffHz;
        [SerializeField] private bool completePerformance;
        [SerializeField] private SongChallenge[] challenges;
        public bool CompletePerformance => completePerformance;
        public SongChallenge ChallengeAt(int oneBasedIndex) =>
            challenges != null && oneBasedIndex > 0 && oneBasedIndex <= challenges.Length
                ? challenges[oneBasedIndex - 1] : null;
        [SerializeField] private bool overridePerformanceBalance;
        [SerializeField] private SongPerformanceBalance performanceBalance = new();
        public SongPerformanceBalance PerformanceBalance => overridePerformanceBalance ? performanceBalance : null;

        public System.Collections.Generic.IReadOnlyList<PerformanceSection> PerformanceSections =>
            performanceSections ?? Array.Empty<PerformanceSection>();
        public string RecordId => recordId;
        public string Difficulty => difficulty;
        public System.Collections.Generic.IReadOnlyList<SongNote> Notes => notes ?? Array.Empty<SongNote>();
        public SongBossSettings? BossSettings => overrideBoss ? bossSettings : null;
        public double Duration
        {
            get
            {
                if (clip == null) return 0d;
                var length = (double)clip.samples / clip.frequency;
                foreach (var cue in Timeline)
                {
                    if (cue.Type != SongEventType.SongEnd) continue;
                    var seconds = cue.Seconds(Bpm, FirstBeatOffset);
                    if (seconds >= 0d && seconds < length) length = seconds;
                }
                return length;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(recordId)) recordId = Guid.NewGuid().ToString("N");
        }
#endif

        public string Title => title;
        public AudioClip Clip => clip;
        public float Bpm => Mathf.Max(1f, bpm);
        public double FirstBeatOffset => firstBeatOffset;
        public System.Collections.Generic.IReadOnlyList<SongEvent> Timeline => timeline ?? Array.Empty<SongEvent>();
    }
}
