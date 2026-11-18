using UnityEngine;

namespace Rimshot
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class BattleAudio : MonoBehaviour
    {
        [SerializeField] private BossBattle battle;
        [SerializeField] private AudioClip warning;
        [SerializeField] private AudioClip attack;
        [SerializeField] private AudioClip counterImpact;
        [SerializeField] private FeverMode fever;
        [SerializeField] private AudioClip feverStart;
        [SerializeField] private AudioClip feverEnd;
        [SerializeField, Range(0f, 1f)] private float effectVolume = 0.78f;
        private AudioSource source;
        private BattlePhase lastPhase;
        [SerializeField] private MusicManager music;
        [SerializeField] private AudioClip patternCue;
        private bool playedLeadBeat;
        [SerializeField] private bool useFantasyEffects = true;
        private AudioClip fantasyWarning;
        private AudioClip fantasyDamage;
        private AudioClip fantasyCounter;

        private void Update()
        {
            if (playedLeadBeat || lastPhase != BattlePhase.Prepare || music == null ||
                music.State != MusicState.Playing || music.AttackWarningRemaining > music.BeatLength ||
                music.AttackWarningRemaining < .12d)
                return;
            playedLeadBeat = true;
            PlayPatternCue(0.32f);
        }

        private void PlayPatternCue(float gain)
        {
            if (patternCue != null)
                source.PlayOneShot(patternCue, gain * PlayerSettings.Get(PlayerSettings.Option.Sfx));
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            fantasyWarning = Resources.Load<AudioClip>("LocalFantasySfx/Warning");
            fantasyDamage = Resources.Load<AudioClip>("LocalFantasySfx/Damage");
            fantasyCounter = Resources.Load<AudioClip>("LocalFantasySfx/Counter");
        }

        private AudioClip ChooseEffect(AudioClip original, AudioClip fantasy) =>
            useFantasyEffects && fantasy != null ? fantasy : original;

#if UNITY_EDITOR
        internal bool FantasyEffectsSelected => useFantasyEffects;
        internal bool HasFantasyEffects => fantasyWarning != null && fantasyDamage != null && fantasyCounter != null;

        internal void ToggleFantasyEffectsForPlaytest()
        {
            source.Stop();
            useFantasyEffects = !useFantasyEffects;
        }
#endif

        private void OnEnable()
        {
            if (battle != null)
                battle.Changed += OnPhase;
            if (fever != null) fever.Changed += OnFever;
        }

        private void OnDisable()
        {
            if (battle != null)
                battle.Changed -= OnPhase;
            if (fever != null) fever.Changed -= OnFever;
        }

        private void OnFever(bool active)
        {
            var clip = active ? feverStart : feverEnd;
            if (clip != null)
                source.PlayOneShot(clip, effectVolume * PlayerSettings.Get(PlayerSettings.Option.Sfx));
        }

        private void OnPhase()
        {
            if (lastPhase == battle.Phase)
                return;
            lastPhase = battle.Phase;
            if (lastPhase == BattlePhase.Prepare) playedLeadBeat = false;
            if (lastPhase == BattlePhase.Qte) PlayPatternCue(0.52f);

            var clip = battle.Phase switch
            {
                BattlePhase.Prepare => ChooseEffect(warning, fantasyWarning),
                BattlePhase.Recovery when battle.Boss is BossState.Stunned or BossState.Defeated => ChooseEffect(counterImpact, fantasyCounter),
                BattlePhase.Victory => ChooseEffect(counterImpact, fantasyCounter),
                BattlePhase.Recovery when battle.Boss == BossState.Attack => ChooseEffect(attack, fantasyDamage),
                BattlePhase.Defeat => ChooseEffect(attack, fantasyDamage),
                _ => null
            };
            if (clip == null) return;
            var emphasis = lastPhase == BattlePhase.Prepare ? .82f :
                battle.Boss == BossState.Attack ? .90f : 1f;
            source.PlayOneShot(clip, emphasis * effectVolume * PlayerSettings.Get(PlayerSettings.Option.Sfx));
        }
    }
}
