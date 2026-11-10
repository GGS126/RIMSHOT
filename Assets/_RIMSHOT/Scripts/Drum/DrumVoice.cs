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

        private void Awake()
        {
            var template = GetComponent<AudioSource>();
            voices = new AudioSource[polyphony];
            voices[0] = template;
            for (var i = 1; i < voices.Length; i++)
            {
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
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
            var hardAttack = strength >= 0.7f || (strength >= 0.35f && variation % 2 == 0);
            var clip = hardAttack ? hardClip : softClip;
            if (clip == null)
                clip = hardAttack ? softClip : hardClip;
            if (clip == null || voices == null)
                return false;

            var active = 0;
            var chosen = -1;
            for (var i = 0; i < voices.Length; i++)
            {
                var index = (nextVoice + i) % voices.Length;
                if (voices[index].isPlaying)
                    active++;
                else if (chosen < 0)
                    chosen = index;
            }

            // 가용 슬롯이 있을 때는 기존 타격의 잔향을 끝까지 유지한다.
            if (chosen < 0)
                chosen = nextVoice;
            nextVoice = (chosen + 1) % voices.Length;
            var voice = voices[chosen];
            if (voice.isPlaying)
                voice.Stop();
            voice.clip = clip;
            voice.pitch = Mathf.Lerp(0.985f, 1.015f, strength) + ((variation++ % 3) - 1) * 0.009f;
            voice.volume = gain * PlayerSettings.Get(PlayerSettings.Option.Drums) * Mathf.Lerp(0.32f, 1f, Mathf.Sqrt(strength))
                / Mathf.Sqrt(Mathf.Min(active + 1, voices.Length));
            voice.Play();
            return true;
        }
    }
}
