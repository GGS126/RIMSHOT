using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    public sealed class BattleFeedback : MonoBehaviour
    {
        [SerializeField] private BossBattle battle;
        [SerializeField] private Renderer bossRenderer;
        [SerializeField] private Transform bossVisual;
        [SerializeField] private UnityEngine.UI.Text health;
        [SerializeField] private UnityEngine.UI.Text status;
        [SerializeField] private UnityEngine.UI.Text restartHint;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock material;
        private Vector3 idleScale;
        private Vector3 idlePosition;
        private InputAction restart;

        private void Awake()
        {
            material = new MaterialPropertyBlock();
            if (bossVisual != null)
            {
                idleScale = bossVisual.localScale;
                idlePosition = bossVisual.localPosition;
            }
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
            if (battle != null)
                battle.Changed += Refresh;
        }

        private void Start() => Refresh();

        private void OnDisable()
        {
            restart.Disable();
            if (battle != null)
                battle.Changed -= Refresh;
        }

        private void OnDestroy() => restart?.Dispose();

        private void Update()
        {
            if (battle != null && battle.IsFinished && battle.CanAcceptInput && restart.WasPressedThisFrame())
                battle.Restart();
        }

        private void Refresh()
        {
            if (battle == null)
                return;
            if (health != null)
                health.text = $"YOU  {battle.PlayerHp}/{battle.PlayerMaxHp}       BOSS  {battle.BossHp}/{battle.BossMaxHp}";
            if (restartHint != null)
                restartHint.enabled = battle.IsFinished;

            var color = battle.Boss switch
            {
                BossState.Prepare => new Color(1f, 0.60f, 0.21f),
                BossState.Attack => new Color(1f, 0.27f, 0.34f),
                BossState.Stunned => new Color(0.34f, 1f, 0.79f),
                BossState.Defeated => new Color(0.32f, 0.34f, 0.44f),
                _ => new Color(0.43f, 0.40f, 0.83f)
            };
            if (status != null)
            {
                status.text = battle.Phase switch
                {
                    BattlePhase.Ready => "GET READY",
                    BattlePhase.FreePlay => "FREE PLAY",
                    BattlePhase.Prepare => "ATTACK INCOMING",
                    BattlePhase.Qte => "COUNTER PATTERN",
                    BattlePhase.Victory => "VICTORY",
                    BattlePhase.Defeat => "DEFEAT",
                    BattlePhase.SongEnded => "SONG COMPLETE",
                    _ => battle.Boss == BossState.Stunned ? "COUNTER!" : "HIT TAKEN"
                };
                status.color = battle.Phase == BattlePhase.Victory ? new Color(0.34f, 1f, 0.79f) : color;
            }
            if (bossRenderer != null)
            {
                bossRenderer.GetPropertyBlock(material);
                material.SetColor(BaseColor, color);
                bossRenderer.SetPropertyBlock(material);
            }
            if (bossVisual != null)
            {
                bossVisual.localScale = idleScale * (battle.Boss == BossState.Defeated ? 0.65f : 1f);
                bossVisual.localPosition = idlePosition + (battle.Boss == BossState.Attack ? Vector3.back * 0.32f : Vector3.zero);
            }
        }
    }
}
