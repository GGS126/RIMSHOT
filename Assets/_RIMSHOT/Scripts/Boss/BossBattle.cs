using System;
using UnityEngine;

namespace Rimshot
{
    public enum BattlePhase { Ready, FreePlay, Prepare, Qte, Recovery, Victory, Defeat, SongEnded }
    public enum BossState { Idle, Prepare, Attack, Stunned, Defeated }

    public sealed class BossBattle : MonoBehaviour
    {
        [SerializeField, Min(1)] private int bossMaxHp = 100;
        [SerializeField, Min(1)] private int playerMaxHp = 100;
        [SerializeField, Min(0.1f)] private float readySeconds = 3f;
        [SerializeField, Min(0.1f)] private float attackInterval = 8f;
        [SerializeField, Min(0.1f)] private float prepareSeconds = 1f;
        [SerializeField, Min(0.1f)] private float challengeSeconds = 5f;
        [SerializeField, Min(0.1f)] private float recoverySeconds = 1.6f;
        [SerializeField, Min(1)] private int counterDamage = 20;
        [SerializeField, Min(1)] private int attackDamage = 20;

        [SerializeField] private FeverMode fever;

        private bool appPaused;
        private bool focused;
        private bool skipResumeFrame;
        private bool songMode;
        private bool songInputBlocked;
        private bool completePerformance;
        public SongChallenge AuthoredChallenge { get; private set; }

        public event Action Changed;
        public event Action Restarted;
        public event Action<bool> ChallengeResolved;
        public BattlePhase Phase { get; private set; }
        public BossState Boss { get; private set; }
        public int BossHp { get; private set; }
        public float CounterImpactBoost { get; private set; }
        public int PlayerHp { get; private set; }
        public int SongChallengePattern { get; private set; }
        public float ChallengeSeconds => challengeSeconds;
        public int BossMaxHp => bossMaxHp;
        public int PlayerMaxHp => playerMaxHp;
        public float RemainingSeconds { get; private set; }
        public bool IsFinished => Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat || Phase == BattlePhase.SongEnded;
        public bool CanAcceptInput => focused && !appPaused && !songInputBlocked && Time.timeScale > 0f;

        private void Awake()
        {
            focused = Application.isFocused;
            Restart();
        }

        private void Update()
        {
            if (songMode || !CanAcceptInput)
                return;
            if (skipResumeFrame)
            {
                skipResumeFrame = false;
                return;
            }
            Advance(Time.deltaTime);
        }

        private void Advance(float elapsed)
        {
            if (IsFinished)
                return;

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - elapsed);
            if (RemainingSeconds > 0f)
                return;

            // 한 프레임에 경고나 패턴 표시 상태를 건너뛰지 않는다.
            switch (Phase)
            {
                case BattlePhase.Ready:
                case BattlePhase.Recovery:
                    Enter(BattlePhase.FreePlay, BossHp == 0 ? BossState.Defeated : BossState.Idle, attackInterval);
                    break;
                case BattlePhase.FreePlay:
                    Enter(BattlePhase.Prepare, BossState.Prepare, prepareSeconds);
                    break;
                case BattlePhase.Prepare:
                    Enter(BattlePhase.Qte, BossState.Prepare, challengeSeconds);
                    break;
                case BattlePhase.Qte:
                    ResolveChallenge(false);
                    break;
            }
        }

        public void SetSongMode(bool enabled, bool complete = false)
        {
            songMode = enabled;
            completePerformance = enabled && complete;
            AuthoredChallenge = null;
        }
        public void SetSongInputBlocked(bool blocked) => songInputBlocked = blocked;

        public void BeginSong()
        {
            if (songMode && Phase == BattlePhase.Ready)
                Enter(BattlePhase.FreePlay, BossState.Idle, 0f);
        }

        public void PrepareSongAttack(SongChallenge authored = null)
        {
            if (songMode && Phase == BattlePhase.FreePlay && BossHp > 0 && PlayerHp > 0)
            {
                AuthoredChallenge = authored;
                Enter(BattlePhase.Prepare, BossState.Prepare, 0f);
            }
        }

        public void StartSongChallenge() => StartChartChallenge(0);

        public void StartChartChallenge(int pattern, SongChallenge authored = null, double beatLength = .5d)
        {
            if (!songMode || BossHp == 0 || PlayerHp == 0 || (Phase != BattlePhase.Prepare && Phase != BattlePhase.FreePlay))
                return;
            AuthoredChallenge = authored;
            SongChallengePattern = pattern;
            var duration = authored == null ? challengeSeconds : Mathf.Max(.25f, authored.DurationBeats) * (float)beatLength;
            Enter(BattlePhase.Qte, BossState.Prepare, duration);
        }

        public void AdvanceSong(float elapsed)
        {
            if (songMode && (Phase == BattlePhase.Qte || Phase == BattlePhase.Recovery))
                Advance(elapsed);
        }

        public void EndSong()
        {
            if (songMode && !IsFinished)
                Enter(BattlePhase.SongEnded, BossHp == 0 ? BossState.Defeated : BossState.Idle, 0f);
        }

        public bool ResolveChallenge(bool success)
        {
            if (Phase != BattlePhase.Qte)
                return false;

            var recovery = success && AuthoredChallenge?.Kind == SongChallengeKind.DualCrash
                ? 0f : recoverySeconds;
            AuthoredChallenge = null;
            if (success)
            {
                CounterImpactBoost = fever == null ? 0f : fever.ActiveIntensity;
                var bonus = fever == null ? 0f : fever.CounterBonus;
                BossHp = Mathf.Max(0, BossHp - counterDamage - Mathf.RoundToInt(counterDamage * bonus));
                if (BossHp == 0)
                    Enter(completePerformance ? BattlePhase.Recovery : BattlePhase.Victory, BossState.Defeated, completePerformance ? recovery : 0f);
                else
                    Enter(BattlePhase.Recovery, BossState.Stunned, recovery);
            }
            else
            {
                PlayerHp = Mathf.Max(0, PlayerHp - attackDamage);
                if (PlayerHp == 0)
                    Enter(completePerformance ? BattlePhase.Recovery : BattlePhase.Defeat, BossState.Attack, recoverySeconds);
                else
                    Enter(BattlePhase.Recovery, BossState.Attack, recoverySeconds);
            }

            ChallengeResolved?.Invoke(success);
            return true;
        }

        public void ConfigureSong(SongBossSettings settings)
        {
            bossMaxHp = Mathf.Max(1, settings.BossHp);
            playerMaxHp = Mathf.Max(1, settings.PlayerHp);
            counterDamage = Mathf.Max(1, settings.CounterDamage);
            attackDamage = Mathf.Max(1, settings.AttackDamage);
            challengeSeconds = Mathf.Max(0.1f, settings.QteSeconds);
        }

        public void Restart()
        {
            CounterImpactBoost = 0f;
            SongChallengePattern = 0;
            AuthoredChallenge = null;
            BossHp = bossMaxHp;
            PlayerHp = playerMaxHp;
            Enter(BattlePhase.Ready, BossState.Idle, readySeconds);
            Restarted?.Invoke();
        }

        private void Enter(BattlePhase phase, BossState boss, float seconds)
        {
            Phase = phase;
            Boss = boss;
            RemainingSeconds = seconds;
            Changed?.Invoke();
        }

        private void OnApplicationPause(bool paused)
        {
            if (appPaused != paused)
                skipResumeFrame = true;
            appPaused = paused;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (focused != hasFocus)
                skipResumeFrame = true;
            focused = hasFocus;
        }
    }
}
