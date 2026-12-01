using System;
using System.Linq;
using UnityEngine;

namespace Rimshot
{
    public enum MusicState { Idle, Scheduled, Playing, Paused, Ended }
    public enum SongEndReason { Completed, Victory, Defeat }

    [DefaultExecutionOrder(-70)]
    [RequireComponent(typeof(AudioSource))]
    public sealed class MusicManager : MonoBehaviour
    {
        [SerializeField] private SongData song;
        [SerializeField] private RhythmManager rhythm;
        [SerializeField] private FlowManager flow;
        [SerializeField] private BossBattle battle;
        [SerializeField] private FeverMode fever;
        [SerializeField, Min(0.1f)] private float startLeadSeconds = 1f;
        [SerializeField, Min(0.1f)] private float resumeLeadSeconds = 0.15f;

        private AudioSource audioSource;
        private float baseVolume;
        private float songGain = 1f;
        private AudioLowPassFilter tileMusicFilter;
        private (SongEventType type, double seconds, int qtePattern)[] timeline = Array.Empty<(SongEventType, double, int)>();
        private int nextEvent;
        private double position;
        private double scheduledDspTime;
        private double scheduledPosition;
        private bool hasStarted;
        private bool pausedByPlayer;
        private bool pausedByApp;
        private bool focused;
        private bool initialized;
        private bool connected;

        public SongData Song => song;
        public bool RhythmOnly => song != null && song.RhythmOnly;
        public void RestartPerformance()
        {
            // Legacy listeners still use this reset signal; no combat timer runs in rhythm mode.
            if (battle != null) battle.Restart();
            if (RhythmOnly) RestartSong();
        }
        public MusicState State { get; private set; }
        public double Position => position;
        public bool IsStarting => RhythmOnly && State == MusicState.Scheduled && !hasStarted;
        public double StartCountdown => IsStarting ? Math.Max(0d, scheduledDspTime - AudioSettings.dspTime) : 0d;
        public double PreviewPosition => IsStarting ? Math.Min(0d, SongTimeAt(AudioSettings.dspTime)) : position;
        public double Duration { get; private set; }
        public double SongTimeAt(double dspTime) => scheduledPosition + (dspTime - scheduledDspTime);

        public void SelectSong(SongData selected)
        {
            if (!initialized && selected != null && selected.Clip != null)
                song = selected;
        }
        public double Remaining => Math.Max(0d, Duration - position);
        public bool FeverCueActive => fever != null && fever.IsActive;
        public double AttackWarningRemaining => Math.Max(0d, attackDeadline - position);
        public double BeatLength => 60d / song.Bpm;
        public double BeatPhase => Mathf.Repeat((float)((position - song.FirstBeatOffset) / BeatLength), 1f);
        private double attackDeadline;
        public double ChallengeAnchor { get; private set; }
        public SongEndReason? EndReason { get; private set; }
        public event Action<SongEventType> EventFired;
        public event Action<SongEndReason> Ended;

        private bool IsPaused => pausedByPlayer || pausedByApp || !focused || Time.timeScale <= 0f;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            baseVolume = audioSource.volume;
        }

        private void OnEnable()
        {
            if (initialized)
                Connect();
        }

        private void Start()
        {
            initialized = true;
            Connect();
        }

        private void Connect()
        {
            if (song == null || song.Clip == null || rhythm == null || flow == null || battle == null)
                return;
            focused = Application.isFocused;
            connected = true;
            rhythm.UsesPerformanceRules = song.TilePlaytest || song.PerformanceSections.Count > 0;
            battle.SetSongMode(true, song.CompletePerformance);
            if (song.BossSettings is { } settings) battle.ConfigureSong(settings);
            if (!RhythmOnly) battle.Restarted += RestartSong;
            RestartPerformance();
            if (RhythmOnly) flow.SetRhythmActive(false);
        }

        private void OnDisable()
        {
            if (!connected)
                return;
            connected = false;
            audioSource.Stop();
            battle.Restarted -= RestartSong;
            battle.SetSongMode(false);
            battle.SetSongInputBlocked(false);
            rhythm.ClearSongClock();
            rhythm.UsesPerformanceRules = false;
            flow.SetTransportPaused(false);
            State = MusicState.Idle;
        }

        public void TogglePause() => SetPaused(!pausedByPlayer);

        public void SetPaused(bool paused)
        {
            if (State == MusicState.Idle || State == MusicState.Ended)
                return;
            pausedByPlayer = paused;
            UpdatePause(AudioSettings.dspTime);
        }

        private void OnApplicationPause(bool paused)
        {
            pausedByApp = paused;
            UpdatePause(AudioSettings.dspTime);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            UpdatePause(AudioSettings.dspTime);
        }

        private void Update()
        {
            if (tileMusicFilter != null)
                tileMusicFilter.enabled = song != null && song.TilePlaytest && PlayerSettings.Get(PlayerSettings.Option.TileMix) >= .5f;
            audioSource.volume = Mathf.Clamp01(0.85f * baseVolume * songGain * PlayerSettings.Get(PlayerSettings.Option.Music));
            var now = AudioSettings.dspTime;
            UpdatePause(now);
            Tick(now);
        }

        private void RestartSong()
        {
            audioSource.Stop();
            audioSource.clip = song.Clip;
            songGain = song.MusicGain;
            if (song.TilePlaytest && tileMusicFilter == null)
            {
                tileMusicFilter = gameObject.AddComponent<AudioLowPassFilter>();
                tileMusicFilter.lowpassResonanceQ = 1f;
            }
            if (tileMusicFilter != null)
            {
                tileMusicFilter.cutoffFrequency = song.TileMixCutoffHz;
                tileMusicFilter.enabled = song.TilePlaytest && PlayerSettings.Get(PlayerSettings.Option.TileMix) >= .5f;
            }
            audioSource.loop = false;
            audioSource.pitch = 1f;
            var clipDuration = (double)song.Clip.samples / song.Clip.frequency;
            timeline = song.Timeline.Select(e => (type: e.Type, seconds: e.Seconds(song.Bpm, song.FirstBeatOffset), qtePattern: e.QtePattern))
                .Where(e => e.seconds >= 0d && e.seconds <= clipDuration)
                .OrderBy(e => e.seconds)
                .ThenBy(e => CuePriority(e.type))
                .ToArray();
            Duration = song.Duration;
            nextEvent = 0;
            position = 0d;
            hasStarted = false;
            pausedByPlayer = false;
            attackDeadline = 0d;
            EndReason = null;
            if (IsPaused)
            {
                State = MusicState.Paused;
                SetTransportGate(false);
            }
            else
                Schedule(AudioSettings.dspTime, startLeadSeconds);
        }

        private void Schedule(double now, float lead)
        {
            if (RhythmOnly && !hasStarted) lead = Mathf.Max(3f, lead);
            var sample = Math.Clamp((int)Math.Round(position * song.Clip.frequency), 0, song.Clip.samples - 1);
            scheduledPosition = (double)sample / song.Clip.frequency;
            scheduledDspTime = now + lead;
            audioSource.timeSamples = sample;
            audioSource.PlayScheduled(scheduledDspTime);
            if (Duration > scheduledPosition)
                audioSource.SetScheduledEndTime(scheduledDspTime + Duration - scheduledPosition);
            rhythm.SetSongClock(song.Bpm, scheduledDspTime - scheduledPosition + song.FirstBeatOffset);
            State = MusicState.Scheduled;
            SetTransportGate(false);
        }

        private void UpdatePause(double now)
        {
            if ((State == MusicState.Scheduled || State == MusicState.Playing) && IsPaused)
            {
                // 정지 시점까지 처리하고 복귀 시 같은 샘플에서 다시 예약한다.
                Tick(now);
                if (State == MusicState.Ended)
                    return;
                audioSource.Stop();
                State = MusicState.Paused;
                SetTransportGate(false);
            }
            else if (State == MusicState.Paused && !IsPaused)
                Schedule(now, hasStarted ? resumeLeadSeconds : startLeadSeconds);
        }

        private void Tick(double now)
        {
            if (State == MusicState.Scheduled && now >= scheduledDspTime)
            {
                State = MusicState.Playing;
                if (!hasStarted)
                {
                    hasStarted = true;
                    battle.BeginSong();
                }
                SetTransportGate(true);
            }
            if (State != MusicState.Playing || (!RhythmOnly && FinishIfBattleEnded()))
                return;

            var target = Math.Min(Duration, Math.Max(position, scheduledPosition + now - scheduledDspTime));
            while (nextEvent < timeline.Length && timeline[nextEvent].seconds <= target && State == MusicState.Playing)
            {
                var cue = timeline[nextEvent++];
                if (cue.seconds >= Duration && cue.type != SongEventType.SongEnd)
                    break;
                if (RhythmOnly) position = Math.Max(position, cue.seconds);
                else AdvanceBattle(cue.seconds, cue.type == SongEventType.SongEnd);
                if (State != MusicState.Playing || (!RhythmOnly && FinishIfBattleEnded()))
                    return;
                Dispatch(cue.type, cue.qtePattern);
            }
            if (State != MusicState.Playing || (!RhythmOnly && FinishIfBattleEnded()))
                return;
            if (RhythmOnly) position = Math.Max(position, target);
            else AdvanceBattle(target, target >= Duration);
            if (State == MusicState.Playing && (RhythmOnly || !FinishIfBattleEnded()) && position >= Duration)
                Dispatch(SongEventType.SongEnd);
        }

        private void AdvanceBattle(double target, bool ending)
        {
            var elapsed = Math.Max(0d, target - position);
            if (battle.Phase == BattlePhase.Recovery && elapsed > battle.RemainingSeconds)
            {
                var recovery = battle.RemainingSeconds;
                position += recovery;
                battle.AdvanceSong(recovery);
                elapsed = Math.Max(0d, target - position);
            }
            position = Math.Max(position, target);
            if (fever != null && !ending) fever.AdvanceTo(position);
            // A challenge expiring exactly on the final cue is cancelled without damage.
            if (!ending || (battle.Phase == BattlePhase.Qte && elapsed > battle.RemainingSeconds + 0.0001d))
                battle.AdvanceSong((float)elapsed);
        }

        private void Dispatch(SongEventType type, int qtePattern = 0)
        {
            if (RhythmOnly && type != SongEventType.SongEnd) return;
            switch (type)
            {
                case SongEventType.BossAttack:
                    attackDeadline = Duration;
                    SongChallenge preview = null;
                    for (var i = nextEvent; i < timeline.Length; i++)
                    {
                        if (timeline[i].type != SongEventType.Qte)
                            continue;
                        attackDeadline = Math.Min(Duration, timeline[i].seconds);
                        preview = song.ChallengeAt(timeline[i].qtePattern);
                        break;
                    }
                    battle.PrepareSongAttack(preview);
                    break;
                case SongEventType.Qte:
                    ChallengeAnchor = position;
                    battle.StartChartChallenge(qtePattern, song.ChallengeAt(qtePattern), BeatLength);
                    break;

                case SongEventType.SongEnd:
                    Finish(RhythmOnly ? SongEndReason.Completed : battle.BossHp == 0 ? SongEndReason.Victory :
                        battle.PlayerHp == 0 ? SongEndReason.Defeat : SongEndReason.Completed);
                    EventFired?.Invoke(type);
                    return;
            }
            EventFired?.Invoke(type);
        }

        private static int CuePriority(SongEventType type) => type switch
        {
            SongEventType.SongEnd => 0,
            SongEventType.FeverEnd => 1,
            SongEventType.FeverStart => 2,
            SongEventType.BossAttack => 3,
            _ => 4
        };

        private bool FinishIfBattleEnded()
        {
            if (battle.Phase != BattlePhase.Victory && battle.Phase != BattlePhase.Defeat)
                return false;
            Finish(battle.Phase == BattlePhase.Victory ? SongEndReason.Victory : SongEndReason.Defeat);
            return true;
        }

        private void Finish(SongEndReason reason)
        {
            audioSource.Stop();
            State = MusicState.Ended;
            EndReason = reason;
            attackDeadline = 0d;
            SetTransportGate(false);
            if (reason == SongEndReason.Completed || song.CompletePerformance)
                battle.EndSong();
            Ended?.Invoke(reason);
        }

        private void SetTransportGate(bool playing)
        {
            rhythm.SetSongJudgmentWindow(playing, scheduledDspTime,
                scheduledDspTime + Duration - scheduledPosition);
            flow.SetTransportPaused(!playing);
            battle.SetSongInputBlocked(!playing && State != MusicState.Ended);
        }
    }
}
