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
        private float hardLayerBalance = .5f;
        private bool cymbal;
        private DrumType instrument;
        private static readonly float[] PitchOffsets = { -.014f, .006f, .012f, -.004f, .002f };

        private void Awake()
        {
            var template = GetComponent<AudioSource>();
            var pad = GetComponent<DrumPad>();
            instrument = pad != null ? pad.Instrument : DrumType.Unassigned;
            cymbal = instrument is DrumType.Crash or DrumType.LeftCrash;
            template.priority = cymbal ? 90 : 72;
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

        public static float Strength(float speed, float softSpeed = 0.8f, float hardSpeed = 6.5f)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed))
                return 0f;
            return Mathf.InverseLerp(softSpeed, hardSpeed, speed);
        }

        private static bool UseHardLayer(float blend, ref float balance)
        {
            if (blend <= 0f) return false;
            if (blend >= 1f) return true;

            balance += blend;
            if (balance < 1f) return false;
            balance -= 1f;
            return true;
        }

        public bool Play(float strength)
        {
            strength = Mathf.Clamp01(strength);
            var layerBlend = Mathf.InverseLerp(.34f, .70f, strength);
            var hardAttack = UseHardLayer(layerBlend, ref hardLayerBalance);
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
            var crashOffset = instrument == DrumType.LeftCrash ? -.018f : 0f;
            voice.pitch = Mathf.Lerp(0.972f, 1.02f, strength) + PitchOffsets[variation] + crashOffset;
            variation = (variation + 1) % PitchOffsets.Length;
            var dynamics = PlayerSettings.Get(PlayerSettings.Option.StrikeDynamics);
            var levelScale = Mathf.Lerp(.64f, Mathf.Lerp(.23f, .96f, Mathf.Pow(strength, .72f)), dynamics);
            var cymbalTrim = cymbal ? Mathf.Lerp(0.78f, 0.9f, strength) : 1f;
            voice.volume = .85f * gain * PlayerSettings.Get(PlayerSettings.Option.Drums) * levelScale * cymbalTrim
                / Mathf.Sqrt(1f + active * 0.72f);
            voice.Play();
            return true;
        }
    }
}
