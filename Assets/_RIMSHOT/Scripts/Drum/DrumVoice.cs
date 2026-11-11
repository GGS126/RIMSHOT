using UnityEngine;

namespace Rimshot
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class DrumVoice : MonoBehaviour
    {
        [SerializeField] private AudioClip softClip;
        [SerializeField] private AudioClip hardClip;
        [SerializeField, Range(2, 8)] private int polyphony = 4;
        [SerializeField, Range(0f, 1f)] private float gain = 0.58f;

        private AudioSource[] voices;
        private int nextVoice;
        private int variation;
        private bool cymbal;
        private static readonly float[] PitchOffsets = { -.014f, .006f, .012f, -.004f, .002f };

        private void Awake()
        {
            var template = GetComponent<AudioSource>();
            var pad = GetComponent<DrumPad>();
            var type = pad != null ? pad.Instrument : DrumType.Unassigned;
            cymbal = type is DrumType.Crash or DrumType.LeftCrash;
            template.priority = cymbal ? 95 : 75;
            voices = new AudioSource[polyphony];
            voices[0] = template;
            for (var i = 1; i < voices.Length; i++)
            {
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.priority = template.priority;
                voice.spatialBlend = template.spatialBlend;
                voice.rolloffMode = template.rolloffMode;
                voice.minDistance = template.minDistance;
                voice.maxDistance = template.maxDistance;
                voice.dopplerLevel = template.dopplerLevel;
                voice.outputAudioMixerGroup = template.outputAudioMixerGroup;
                voices[i] = voice;
            }
        }

        public static float Strength(DrumType instrument, float speed, float softSpeed = 0.8f, float hardSpeed = 6.5f)
        {
            if (instrument == DrumType.Kick)
                return 0.66f;
            if (float.IsNaN(speed) || float.IsInfinity(speed))
                return 0f;
            return Mathf.InverseLerp(softSpeed, hardSpeed, speed);
        }

        public bool Play(float strength)
        {
            var hardAttack = strength >= 0.66f || (strength >= 0.38f && variation % 3 == 1);
            var clip = hardAttack ? hardClip : softClip;
            if (clip == null)
                clip = hardAttack ? softClip : hardClip;
            if (clip == null || voices == null)
                return false;

            var active = 0;
            var chosen = -1;
            var quietest = nextVoice;
            var quietestLevel = float.PositiveInfinity;
            for (var i = 0; i < voices.Length; i++)
            {
                var index = (nextVoice + i) % voices.Length;
                var playing = voices[index];
                if (playing.isPlaying)
                {
                    active++;
                    var remaining = playing.clip != null && playing.clip.length > 0f
                        ? 1f - Mathf.Clamp01(playing.time / playing.clip.length) : 0f;
                    var level = playing.volume * remaining * remaining;
                    if (level < quietestLevel)
                    {
                        quietestLevel = level;
                        quietest = index;
                    }
                }
                else if (chosen < 0)
                    chosen = index;
            }

            // 가용 슬롯이 있을 때는 기존 타격의 잔향을 끝까지 유지한다.
            if (chosen < 0)
                chosen = quietest;
            nextVoice = (chosen + 1) % voices.Length;
            var voice = voices[chosen];
            if (voice.isPlaying)
                voice.Stop();
            voice.clip = clip;
            voice.pitch = Mathf.Lerp(0.972f, 1.02f, strength) + PitchOffsets[variation];
            variation = (variation + 1) % PitchOffsets.Length;
            var levelScale = Mathf.Lerp(0.23f, 0.96f, Mathf.Pow(Mathf.Clamp01(strength), 0.72f));
            var cymbalTrim = cymbal ? Mathf.Lerp(0.78f, 0.9f, strength) : 1f;
            voice.volume = gain * PlayerSettings.Get(PlayerSettings.Option.Drums) * levelScale * cymbalTrim
                / Mathf.Sqrt(1f + active * 0.72f);
            voice.Play();
            return true;
        }
    }
}
