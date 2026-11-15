using UnityEngine;

namespace Rimshot
{
    public sealed class PulseCoreVisual : MonoBehaviour
    {
        [SerializeField] private BossBattle battle;
        [SerializeField] private MusicManager music;
        [SerializeField] private FeverMode fever;
        [SerializeField] private CrowdHype crowd;
        [SerializeField] private Transform body;
        [SerializeField] private Transform core;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform ring;
        [SerializeField] private Renderer coreGlow;
        [SerializeField] private Renderer ringGlow;
        [SerializeField] private Renderer warningLights;
        [SerializeField] private Renderer wave;
        [SerializeField] private Renderer sparks;

        private static readonly int Tint = Shader.PropertyToID("_BaseColor");
        private static readonly Color Blue = new(0.22f, 0.85f, 1f);
        private static readonly Color Violet = new(0.76f, 0.45f, 1f);
        private static readonly Color Amber = new(1f, 0.64f, 0.22f);
        private static readonly Color Red = new(1f, 0.24f, 0.28f);
        private static readonly Color Mint = new(0.42f, 1f, 0.81f);

        private MaterialPropertyBlock properties;
        private QteSequence sequence;
        private BossState previousBoss;
        private BattlePhase previousPhase;
        private float phaseAge;
        private float warningDuration;
        private float ringAngle;
        private double previousSongPosition;
        private double nextFever;
        private int feverCueIndex;
        private float tutorialBeat;

        private void OnEnable()
        {
            if (battle == null) return;
            properties ??= new MaterialPropertyBlock();
            sequence = battle.GetComponent<QteSequence>();
            battle.Changed += OnBattleChanged;
            battle.Restarted += ResetPose;
            ResetPose();
        }

        private void OnDisable()
        {
            if (battle == null) return;
            battle.Changed -= OnBattleChanged;
            battle.Restarted -= ResetPose;
        }

        private void ResetPose()
        {
            previousBoss = battle.Boss;
            previousPhase = battle.Phase;
            previousSongPosition = 0d;
            phaseAge = ringAngle = tutorialBeat = warningDuration = 0f;
            feverCueIndex = 0;
            nextFever = double.PositiveInfinity;
            body.gameObject.SetActive(true);
            RenderPose(0f);
        }

        private void OnBattleChanged()
        {
            if (previousBoss != battle.Boss || previousPhase != battle.Phase)
            {
                phaseAge = 0f;
                if (battle.Phase == BattlePhase.Prepare)
                    warningDuration = Mathf.Max(.1f, WarningRemaining());
            }
            previousBoss = battle.Boss;
            previousPhase = battle.Phase;
        }

        private void LateUpdate()
        {
            if (battle == null) return;
            var delta = battle.CanAcceptInput && !StageMenuPanels.PerformancePaused ? Time.deltaTime : 0f;
            RenderPose(delta);
        }

        private float WarningRemaining() => music != null && music.isActiveAndEnabled && music.Song != null
            ? (float)music.AttackWarningRemaining : battle.RemainingSeconds;

        private void RenderPose(float delta)
        {
            phaseAge += delta;
            var song = music != null && music.isActiveAndEnabled ? music.Song : null;
            var position = song != null && battle.Phase != BattlePhase.Ready ? music.Position : 0d;
            var beat = song != null ? (float)((position - song.FirstBeatOffset) / music.BeatLength) : tutorialBeat;
            tutorialBeat += delta * 2f;
            var step = song != null ? Mathf.Clamp((float)((position - previousSongPosition) / music.BeatLength), 0f, .25f) : delta * 2f;
            previousSongPosition = position;

            if (song != null && nextFever <= position)
                nextFever = double.PositiveInfinity;
            if (song != null && double.IsPositiveInfinity(nextFever))
            {
                while (feverCueIndex < song.Timeline.Count)
                {
                    var cue = song.Timeline[feverCueIndex++];
                    if (cue.Type != SongEventType.FeverStart) continue;
                    var time = cue.Seconds(song.Bpm, song.FirstBeatOffset);
                    if (time <= position) continue;
                    nextFever = time;
                    break;
                }
            }

            var build = song != null ? Mathf.Clamp01(1f - (float)((nextFever - position) / (music.BeatLength * 8d))) : 0f;
            var energy = Mathf.Max(build, crowd != null ? crowd.Energy * .75f : 0f);
            if (fever != null && fever.IsActive) energy = 1f;
            var hp = battle.BossHp / (float)Mathf.Max(1, battle.BossMaxHp);
            var critical = hp <= .30f;
            var damaged = hp <= .60f;
            var preparing = battle.Phase == BattlePhase.Prepare;
            var qte = battle.Phase == BattlePhase.Qte;
            var counter = battle.Boss == BossState.Stunned;
            var attacking = battle.Boss == BossState.Attack;
            var defeated = battle.Boss == BossState.Defeated;
            var effects = PlayerSettings.Get(PlayerSettings.Option.Stage);
            var chargeProgress = preparing ? 1f - Mathf.Clamp01(WarningRemaining() / Mathf.Max(.1f, warningDuration)) : 0f;
            var charge = qte ? 1f : preparing ? Mathf.SmoothStep(.24f, 1f, chargeProgress) : 0f;
            var pulse = .5f + .5f * Mathf.Cos(beat * Mathf.PI * (critical ? 4f : 2f));
            var recoil = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseAge / .52f));
            var collapse = defeated ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((phaseAge - .15f) / .65f)) : 0f;
            var strikeStrength = sequence != null ? sequence.CounterStrikeStrength : .5f;
            var impact = Mathf.Clamp01(Mathf.Lerp(.50f, .94f, strikeStrength) + battle.CounterImpactBoost * .2f);

            var hitReaction = counter || defeated;
            var stagger = hitReaction ? recoil * impact : 0f;
            var powerDrop = hitReaction ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(phaseAge / .22f)) : 0f;
            if (!defeated)
                ringAngle = Mathf.Repeat(ringAngle + step * (12f + 24f * energy + 38f * charge), 360f);
            body.localPosition = new Vector3(0f, .055f * Mathf.Sin(beat * Mathf.PI * .5f) - .64f * collapse,
                hitReaction ? .40f * stagger : attacking ? -.36f * recoil : -.12f * charge);
            body.localRotation = Quaternion.Euler(hitReaction ? -16f * stagger : 7f * charge, 0f, 18f * collapse);
            body.localScale = Vector3.one * Mathf.Lerp(1f, .48f, collapse);
            var sway = Mathf.Sin(beat * Mathf.PI) * (4f + 8f * energy);
            var armPose = sway + 39f * charge + 29f * stagger - 54f * collapse;
            leftArm.localRotation = Quaternion.Euler(-42f * charge, 13f * charge, -armPose);
            rightArm.localRotation = Quaternion.Euler(-42f * charge, -13f * charge, armPose);
            core.localScale = Vector3.one * (1f + effects * (.07f + .09f * energy) * pulse + .12f * charge - .12f * powerDrop - .35f * collapse);
            ring.localRotation = Quaternion.Euler(12f, -18f, ringAngle);

            var tint = Color.Lerp(Blue, Violet, energy * .8f);
            if (damaged) tint = Color.Lerp(tint, critical ? Red : Amber, .32f + .36f * pulse);
            if (preparing || qte) tint = Color.Lerp(Amber, Red, charge * .62f);
            if (counter) tint = Color.Lerp(tint, Mint, recoil);
            if (attacking) tint = Color.Lerp(tint, Red, recoil);
            if (defeated) tint = Color.Lerp(Amber, Color.black, collapse);
            var flare = defeated ? impact * Mathf.Clamp01(1f - phaseAge / .25f) : counter ? recoil * impact : 0f;
            SetTint(coreGlow, Color.Lerp(tint, Color.white, .32f * flare * effects) *
                (1f - .58f * powerDrop * effects));
            SetTint(ringGlow, tint * (.55f + effects * (.19f * pulse + .20f * energy)));
            SetTint(warningLights, defeated ? Amber * (1f - collapse) :
                charge > 0f ? Color.Lerp(Amber, Red, charge) * (.4f + .6f * charge) :
                damaged ? (critical ? Red : Amber) * (.65f + .35f * pulse) : Blue * .36f);

            var release = Mathf.Clamp01(phaseAge / (qte ? .32f : .46f));
            wave.enabled = effects > 0f && (preparing || (release < 1f && (qte || attacking || hitReaction)));
            if (wave.enabled)
            {
                var travel = Mathf.Sin(release * Mathf.PI * .5f);
                var size = preparing ? Mathf.Lerp(1.48f, .48f, charge) :
                    Mathf.Lerp(.48f, defeated ? 2.5f : 1.65f, travel);
                wave.transform.localScale = Vector3.one * size;
                wave.transform.localPosition = new Vector3(0f, 0f, -.44f - (preparing ? 0f : .72f * travel));
                var brightness = preparing ? Mathf.Lerp(.16f, .52f, charge) : (1f - release) * (1f - release);
                SetTint(wave, (defeated || preparing || qte ? Amber : counter ? Mint : Red) *
                    (effects * brightness));
            }

            var damageSpark = damaged && Mathf.Repeat(beat, critical ? 2f : 4f) < .19f;
            sparks.enabled = effects > 0f && collapse < .9f && (damageSpark || flare > .08f);
            if (sparks.enabled)
            {
                sparks.transform.localScale = Vector3.one * (1f + .32f * (1f - flare));
                SetTint(sparks, (counter ? Mint : Amber) * effects);
            }
            body.gameObject.SetActive(!defeated || collapse < 1f);
        }

        private void SetTint(Renderer target, Color color)
        {
            properties.SetColor(Tint, color);
            target.SetPropertyBlock(properties);
        }
    }
}
