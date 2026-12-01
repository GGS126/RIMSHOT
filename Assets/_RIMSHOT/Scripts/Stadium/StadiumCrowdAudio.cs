using UnityEngine;

namespace Rimshot
{
    public sealed class StadiumCrowdAudio : MonoBehaviour
    {
        [SerializeField] private MusicManager music;
        [SerializeField] private CrowdHype hype;
        [SerializeField] private AudioSource ambience;
        [SerializeField] private AudioSource reaction;
        [SerializeField, Range(0, 1)] private float volume = 0.65f;

        private BossBattle battle;
        private AudioClip recordedCheer;
        private double nextRecordedCheer;
        private float reactionGain;
        private float reactionAge;
        private bool recordedReaction;
        private MusicState lastState;
        private int priority;
        private bool suspended;

        private void OnEnable()
        {
            recordedCheer = Resources.Load<AudioClip>("Crowd/voicebosch-crowd-cheering-198411");
            if(recordedCheer!=null)recordedCheer.LoadAudioData();
            battle = FindFirstObjectByType<BossBattle>();
            if (battle != null) battle.Restarted += ResetPlayback;
            ResetPlayback();
            hype.Cue += OnCue;
        }

        private void OnDisable()
        {
            hype.Cue -= OnCue;
            if (battle != null) battle.Restarted -= ResetPlayback;
            ResetPlayback();
        }

        private void ResetPlayback()
        {
            nextRecordedCheer = 0d; recordedReaction = false; reactionAge = 0f; priority = 0;
            ambience.Stop();
            reaction.Stop();
            lastState = MusicState.Idle;
            suspended = false;
        }

        private void Update()
        {
            var state = music.State;
            if (state == MusicState.Scheduled && lastState is MusicState.Ended or MusicState.Idle)
                nextRecordedCheer = 0d;
            if (state == MusicState.Paused || (state == MusicState.Scheduled && suspended))
            {
                if (!suspended)
                {
                    ambience.Pause();
                    reaction.Pause();
                    suspended = true;
                }
                lastState = state;
                return;
            }

            if (state == MusicState.Playing)
            {
                if (suspended)
                {
                    ambience.UnPause();
                    reaction.UnPause();
                    suspended = false;
                }

            }
            else if (state == MusicState.Ended)
            {
                if (lastState != state && priority < 5)
                    reaction.Stop();
                ambience.Stop();
            }
            else if (lastState != state)
            {
                ambience.Stop();
                reaction.Stop();
            }
            if (recordedReaction && reaction.isPlaying && state is MusicState.Playing or MusicState.Ended)
            {
                var age = reactionAge += Time.unscaledDeltaTime;
                reaction.volume = reactionGain * PlayerSettings.Get(PlayerSettings.Option.Crowd) *
                    Mathf.Clamp01(age / .12f) * Mathf.Clamp01((3.2f - age) / .6f);
                if (age >= 3.2f) { reaction.Stop(); recordedReaction = false; }
            }
            lastState = state;
        }

        private void OnCue(CrowdCue cue)
        {
            if (music.State != MusicState.Playing && cue is not (CrowdCue.Victory or CrowdCue.Finale))
                return;
            switch (cue)
            {
                case CrowdCue.Clap: break;
                case CrowdCue.Cheer: PlayReaction(3, 0.47f); break;
                case CrowdCue.Fever: PlayReaction(4, 0.48f); break;
                case CrowdCue.Victory: PlayReaction(5, 0.55f); break;
                case CrowdCue.Finale: PlayReaction(5, 0.42f); break;
            }
        }

        private void PlayReaction(int rank, float gain)
        {
            if (recordedCheer == null || (reaction.isPlaying && priority >= rank))
                return;

            if (music.Position < nextRecordedCheer) return;
            nextRecordedCheer = music.Position + 8d;
            reaction.Stop();
            recordedReaction = true;
            reactionAge = 0f;
            reactionGain = .72f * volume * Mathf.Min(gain, .36f);
            reaction.clip = recordedCheer;
            reaction.volume = 0f;
            reaction.Play();
            // The recording opens quietly; use its clear cheering section without editing the file.
            reaction.time=Mathf.Min(8f,Mathf.Max(0f,recordedCheer.length-3.2f));
            priority = rank;
        }
    }
}
