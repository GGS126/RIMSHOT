using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    public sealed class BattleFeedback : MonoBehaviour
    {
        [SerializeField] private BossBattle battle;
        [SerializeField] private UnityEngine.UI.Text health;
        [SerializeField] private UnityEngine.UI.Image bossHealthFill;
        [SerializeField] private UnityEngine.UI.Text status;
        [SerializeField] private UnityEngine.UI.Text restartHint;
        [SerializeField] private MusicManager music;
        [SerializeField] private FeverMode fever;
        [SerializeField] private UnityEngine.UI.Text feverLabel;

        private InputAction restart;
        private int lastWarningBeat = -1;
        private int lastFeverTenth = -1;
        private float displayedHealth = 1f;
        private bool rhythmHud;

        internal void ConfigureRhythmHud()
        {
            rhythmHud = true;
            transform.position = new Vector3(0f, 2.65f, 3.02f);
            transform.localScale = Vector3.one * .0018f;
            if (health != null) health.font = StageMenuPanels.MenuFont;
            if (status != null) status.font = StageMenuPanels.MenuFont;
            if (feverLabel != null) feverLabel.enabled = false;
            Refresh();
        }

        private void Awake()
        {
            restart = new InputAction(type: InputActionType.Button);
            restart.AddBinding("<XRController>{RightHand}/primaryButton");
            restart.AddBinding("<XRController>{LeftHand}/primaryButton");
#if UNITY_EDITOR
            restart.AddBinding("<Keyboard>/r");
#endif
        }

        private void OnEnable()
        {
            restart.Enable();
            if (battle != null) battle.Changed += Refresh;
        }

        private void Start() => Refresh();

        private void OnDisable()
        {
            restart.Disable();
            if (battle != null) battle.Changed -= Refresh;
        }

        private void OnDestroy() => restart?.Dispose();

        private void Update()
        {
            if (battle == null) return;
            if (battle.IsFinished && battle.CanAcceptInput && restart.WasPressedThisFrame())
                battle.Restart();
            UpdateHealthBar(battle.CanAcceptInput && !StageMenuPanels.PerformancePaused ? Time.deltaTime : 0f);
            UpdateCountdowns();
        }

        private float BossHealth => battle.BossHp / (float)Mathf.Max(1, battle.BossMaxHp);

        private void Refresh()
        {
            if (battle == null) return;
            if (health != null)
                health.text = rhythmHud ? $"{battle.BossHp} / {battle.BossMaxHp}" :
                    $"YOU {battle.PlayerHp}/{battle.PlayerMaxHp}    ·    CORE {battle.BossHp}/{battle.BossMaxHp}";
            if (restartHint != null) restartHint.enabled = battle.IsFinished;
            if (battle.Phase == BattlePhase.Ready) displayedHealth = BossHealth;
            lastWarningBeat = -1;
            if (status != null)
            {
                status.text = rhythmHud ? battle.Phase switch
                {
                    BattlePhase.Ready => "공연 준비",
                    BattlePhase.Prepare => "에너지 충전",
                    BattlePhase.Qte => "공격 진행",
                    BattlePhase.Recovery => battle.Boss == BossState.Stunned ? "코어 무력화" : "공격 종료",
                    _ => BossHealth <= .3f ? "! 코어 손상" : "가동 중"
                } : battle.Phase switch
                {
                    BattlePhase.Ready => "GET READY",
                    BattlePhase.FreePlay => BossHealth <= .3f ? "CORE CRITICAL" : "",
                    BattlePhase.Prepare => "ATTACK INCOMING",
                    BattlePhase.Qte => "COUNTER PATTERN",
                    BattlePhase.Victory => "VICTORY",
                    BattlePhase.Defeat => "DEFEAT",
                    BattlePhase.SongEnded => "SONG COMPLETE",
                    _ => battle.Boss == BossState.Stunned ? "COUNTER!" : "HIT TAKEN"
                };
                status.color = battle.Boss switch
                {
                    BossState.Prepare => new Color32(255, 188, 101, 255),
                    BossState.Attack => new Color32(255, 130, 139, 255),
                    BossState.Stunned or BossState.Defeated => new Color32(120, 245, 207, 255),
                    _ when BossHealth <= .3f => new Color32(255, 130, 139, 255),
                    _ => new Color32(208, 225, 245, 255)
                };
            }
            UpdateHealthBar(0f);
            UpdateCountdowns();
        }

        private void UpdateHealthBar(float delta)
        {
            if (bossHealthFill == null) return;
            var hp = BossHealth;
            displayedHealth = Mathf.MoveTowards(displayedHealth, hp, delta * .85f);
            bossHealthFill.rectTransform.anchorMax = new Vector2(displayedHealth, 1f);
            bossHealthFill.color = hp <= .3f ? new Color32(255, 99, 115, 255) :
                hp <= .6f ? new Color32(255, 185, 91, 255) : new Color32(88, 221, 236, 255);
        }

        private void UpdateCountdowns()
        {
            if (rhythmHud) return;
            if (battle.Phase == BattlePhase.Prepare && status != null)
            {
                var hasMusic = music != null && music.isActiveAndEnabled && music.Song != null;
                var remaining = hasMusic ? music.AttackWarningRemaining : battle.RemainingSeconds;
                var beat = hasMusic ? music.BeatLength : .5d;
                var beats = Mathf.Max(1, Mathf.CeilToInt((float)(remaining / beat)));
                if (beats != lastWarningBeat)
                {
                    lastWarningBeat = beats;
                    status.text = $"반격 패턴까지  {beats}박";
                }
            }
            if (feverLabel == null) return;
            var active = fever != null && fever.IsActive;
            feverLabel.enabled = active;
            var tenth = active ? Mathf.CeilToInt((float)fever.Remaining * 10f) : -1;
            if (tenth == lastFeverTenth) return;
            lastFeverTenth = tenth;
            if (active) feverLabel.text = $"FEVER   {tenth / 10f:0.0}s";
        }
    }
}
