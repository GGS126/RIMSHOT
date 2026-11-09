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
        [SerializeField] private MusicManager music;
        [SerializeField] private FeverMode fever;
        [SerializeField] private LineRenderer cueRing;
        [SerializeField] private UnityEngine.UI.Text feverLabel;
        private InputAction restart;
        private float phaseTime;
        private int lastWarningBeat;
        private int lastFeverTenth = -1;
        private Color phaseColor;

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
            if (battle != null && battle.CanAcceptInput)
                phaseTime += Time.deltaTime;
            UpdatePresentation();
        }

        private void Refresh()
        {
            if (battle == null)
                return;
            if (health != null)
                health.text = $"YOU  {battle.PlayerHp}/{battle.PlayerMaxHp}       BOSS  {battle.BossHp}/{battle.BossMaxHp}";
            if (restartHint != null)
                restartHint.enabled = battle.IsFinished;

            phaseTime = 0f;
            lastWarningBeat = -1;
            var color = battle.Boss switch
            {
                BossState.Prepare => new Color(1f, 0.60f, 0.21f),
                BossState.Attack => new Color(1f, 0.27f, 0.34f),
                BossState.Stunned => new Color(0.34f, 1f, 0.79f),
                BossState.Defeated => new Color(0.32f, 0.34f, 0.44f),
                _ => new Color(0.43f, 0.40f, 0.83f)
            };
            phaseColor = color;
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
            UpdatePresentation();
        }

        private void UpdatePresentation()
        {
            if (battle == null)
                return;

            var hasMusic = music != null && music.Song != null && music.State != MusicState.Idle;
            var beat = hasMusic ? music.BeatLength : 0.5d;
            var intensity = fever == null ? 0.7f : fever.EffectIntensity;

            var warning = battle.Phase == BattlePhase.Prepare;
            var qte = battle.Phase == BattlePhase.Qte;
            var counter = battle.Boss == BossState.Stunned || battle.Boss == BossState.Defeated;
            var reaction = counter || battle.Boss == BossState.Attack;
            var reactionLife = Mathf.Clamp01(phaseTime / 0.38f);
            var anticipation = warning || qte;
            var pulse = hasMusic ? Mathf.Cos((float)music.BeatPhase * 2f * Mathf.PI) : Mathf.Cos(phaseTime * 4f * Mathf.PI);
            var boost = battle.CounterImpactBoost;
            var energy = counter ? 1f + 0.5f * boost : 1f;
            if (warning && status != null)
            {
                var remaining = hasMusic ? music.AttackWarningRemaining : battle.RemainingSeconds;
                var beats = Mathf.Max(1, Mathf.CeilToInt((float)(remaining / beat)));
                if (beats != lastWarningBeat)
                {
                    lastWarningBeat = beats;
                    status.text = $"ATTACK INCOMING  |  {beats} BEATS";
                }
            }

            if (bossVisual != null)
            {
                var motion = anticipation ? -0.09f - 0.035f * pulse :
                    reaction ? (counter ? 0.24f : -0.32f) * (1f - reactionLife) * energy : 0f;
                bossVisual.localPosition = idlePosition + Vector3.forward * motion * intensity;
                var scale = battle.Boss == BossState.Defeated ? 0.65f : 1f;
                if (anticipation) scale *= 1f + (0.07f + 0.035f * pulse) * intensity;
                bossVisual.localScale = idleScale * scale;
            }

            if (cueRing != null)
            {
                cueRing.enabled = intensity > 0f && (anticipation || (reaction && reactionLife < 1f));
                if (cueRing.enabled)
                {
                    var size = anticipation ? 1f + 0.06f * pulse : 0.8f + reactionLife * energy;
                    cueRing.transform.localScale = Vector3.one * size;
                    var color = phaseColor;
                    color.a = intensity * (anticipation ? 0.58f : 0.78f * (1f - reactionLife));
                    cueRing.startColor = cueRing.endColor = color;
                }
            }

            if (feverLabel != null)
            {
                var active = fever != null && fever.IsActive;
                feverLabel.enabled = active;
                var tenth = active ? Mathf.CeilToInt((float)fever.Remaining * 10f) : -1;
                if (tenth != lastFeverTenth)
                {
                    lastFeverTenth = tenth;
                    if (active) feverLabel.text = $"FEVER   {tenth / 10f:0.0}s";
                }
            }
        }
    }
}
