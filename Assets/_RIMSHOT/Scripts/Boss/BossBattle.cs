using System;
using UnityEngine;

namespace Rimshot
{
    public enum BattlePhase { Ready, FreePlay, Prepare, Qte, Recovery, Victory, Defeat }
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

        private bool appPaused;
        private bool focused;
        private bool skipResumeFrame;

        public event Action Changed;
        public event Action Restarted;
        public event Action<bool> ChallengeResolved;
        public BattlePhase Phase { get; private set; }
        public BossState Boss { get; private set; }
        public int BossHp { get; private set; }
        public int PlayerHp { get; private set; }
        public int BossMaxHp => bossMaxHp;
        public int PlayerMaxHp => playerMaxHp;
        public float RemainingSeconds { get; private set; }
        public bool IsFinished => Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat;
        public bool CanAcceptInput => focused && !appPaused && Time.timeScale > 0f;

        private void Awake()
        {
            focused = Application.isFocused;
            Restart();
        }

        private void Update()
        {
            if (!CanAcceptInput)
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
                    Enter(BattlePhase.FreePlay, BossState.Idle, attackInterval);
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

        public bool ResolveChallenge(bool success)
        {
            if (Phase != BattlePhase.Qte)
                return false;

            if (success)
            {
                BossHp = Mathf.Max(0, BossHp - counterDamage);
                if (BossHp == 0)
                    Enter(BattlePhase.Victory, BossState.Defeated, 0f);
                else
                    Enter(BattlePhase.Recovery, BossState.Stunned, recoverySeconds);
            }
            else
            {
                PlayerHp = Mathf.Max(0, PlayerHp - attackDamage);
                if (PlayerHp == 0)
                    Enter(BattlePhase.Defeat, BossState.Attack, 0f);
                else
                    Enter(BattlePhase.Recovery, BossState.Attack, recoverySeconds);
            }

            ChallengeResolved?.Invoke(success);
            return true;
        }

        public void Restart()
        {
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
