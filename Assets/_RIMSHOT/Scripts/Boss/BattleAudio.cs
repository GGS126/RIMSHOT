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

        private void Update()
        {
            if (playedLeadBeat || lastPhase != BattlePhase.Prepare || music == null ||
                music.State != MusicState.Playing || music.AttackWarningRemaining > music.BeatLength)
                return;
            playedLeadBeat = true;
            PlayPatternCue(0.32f);
        }

        private void PlayPatternCue(float gain)
        {
            if (patternCue != null)
                source.PlayOneShot(patternCue, gain * PlayerSettings.Get(PlayerSettings.Option.Sfx));
        }

        private void Awake() => source = GetComponent<AudioSource>();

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
            if (lastPhase == BattlePhase.Qte) PlayPatternCue(0.62f);

            var clip = battle.Phase switch
            {
                BattlePhase.Prepare => warning,
                BattlePhase.Recovery when battle.Boss is BossState.Stunned or BossState.Defeated => counterImpact,
                BattlePhase.Victory => counterImpact,
                BattlePhase.Recovery when battle.Boss == BossState.Attack => attack,
                BattlePhase.Defeat => attack,
                _ => null
            };
            if (clip != null)
                source.PlayOneShot(clip, effectVolume * PlayerSettings.Get(PlayerSettings.Option.Sfx));
        }
    }
}
