using UnityEngine;

namespace Rimshot
{
    public sealed class StadiumCrowdAudio : MonoBehaviour
    {
        [SerializeField] private MusicManager music;
        [SerializeField] private CrowdHype hype;
        [SerializeField] private AudioSource ambience;
        [SerializeField] private AudioSource reaction;
        [SerializeField] private AudioClip clap;
        [SerializeField] private AudioClip cheer;
        [SerializeField] private AudioClip chant;
        [SerializeField] private AudioClip fever;
        [SerializeField] private AudioClip victory;
        [SerializeField, Range(0, 1)] private float volume = 0.65f;

        private BossBattle battle;
        private AudioClip recordedCheer;
        private double nextRecordedCheer;
        private float reactionGain;
        private float reactionAge;
        private bool recordedReaction;
        private MusicState lastState;
        private int lastBeat = -1;
        private int priority;
        private bool suspended;

        private void OnEnable()
        {
            recordedCheer = Resources.Load<AudioClip>("Crowd/voicebosch-crowd-cheering-198411");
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
            lastBeat = -1;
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
                if (!ambience.isPlaying && ambience.clip != null)
                {
                    ambience.volume = 0f;
                    ambience.Play();
                }

                ambience.volume = Mathf.MoveTowards(ambience.volume, 0.72f * volume * PlayerSettings.Get(PlayerSettings.Option.Crowd) * Mathf.Lerp(0.12f, 0.28f, hype.Energy),
                    0.35f * Time.unscaledDeltaTime);
                var beat = Mathf.FloorToInt((float)((music.Position - music.Song.FirstBeatOffset) / music.BeatLength));
                if (beat != lastBeat && beat >= 0 && beat % 4 == 0 && hype.Energy >= 0.55f)
                    PlayReaction(chant, 1, 0.22f);
                lastBeat = beat;
            }
            else if (state == MusicState.Ended)
            {
                if (lastState != state && priority < 5)
                    reaction.Stop();
                ambience.volume = Mathf.MoveTowards(ambience.volume, 0f, 0.23f * Time.unscaledDeltaTime);
                if (ambience.volume <= 0f) ambience.Stop();
            }
            else if (lastState != state)
            {
                ambience.Stop();
                reaction.Stop();
                lastBeat = -1;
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
                case CrowdCue.Clap: PlayReaction(clap, 2, 0.32f); break;
                case CrowdCue.Cheer: PlayReaction(cheer, 3, 0.47f); break;
                case CrowdCue.Fever: PlayReaction(fever, 4, 0.48f); break;
                case CrowdCue.Victory: PlayReaction(victory, 5, 0.55f); break;
                case CrowdCue.Finale: PlayReaction(victory, 5, 0.42f); break;
            }
        }

        private void PlayReaction(AudioClip clip, int rank, float gain)
        {
            if (clip == null || (reaction.isPlaying && priority >= rank))
                return;
            bool useRecording = rank >= 3 && recordedCheer != null;
            if (useRecording && music.Position < nextRecordedCheer) return;
            if (useRecording) nextRecordedCheer = music.Position + 8d;
            reaction.Stop();
            recordedReaction = useRecording;
            reactionAge = 0f;
            reactionGain = .72f * volume * (useRecording ? Mathf.Min(gain, .36f) : gain);
            reaction.clip = useRecording ? recordedCheer : clip;
            reaction.volume = (useRecording ? 0f : reactionGain) * PlayerSettings.Get(PlayerSettings.Option.Crowd);
            reaction.Play();
            priority = rank;
        }
    }
}
