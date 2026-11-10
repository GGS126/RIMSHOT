using UnityEngine;

namespace Rimshot
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class DrumPad : MonoBehaviour
    {
        [SerializeField] private DrumType instrument;
        [SerializeField] private Renderer surfaceRenderer;
        [SerializeField] private AudioClip strikeSound;
        [SerializeField] private Color baseColor = Color.gray;
        [SerializeField] private Color hitColor = Color.white;
        [SerializeField, Min(0.01f)] private float radius = 0.15f;
        [SerializeField, Min(0)] private float cooldown = 0.035f;
        [SerializeField, Min(0.01f)] private float flashDuration = 0.12f;

        [SerializeField, Min(0f)] private float softStrikeSpeed = 0.8f;
        [SerializeField, Min(0.1f)] private float hardStrikeSpeed = 6.5f;

        public float StrikeStrength(float speed) => DrumVoice.Strength(instrument, speed,
            softStrikeSpeed, Mathf.Max(softStrikeSpeed + 0.1f, hardStrikeSpeed));

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock properties;
        private AudioSource audioSource;
        private DrumVoice drumVoice;
        private Color flashColor;
        private readonly System.Collections.Generic.Dictionary<DrumStick, float> lastStickHits = new();
        private float lastButtonHit = float.NegativeInfinity;
        private float lastHit = float.NegativeInfinity;
        private bool flashing;
        private bool guided;
        private Color RestColor => guided ? Color.Lerp(baseColor, hitColor, 0.55f) : baseColor;

        public DrumType Instrument => instrument;
        public event System.Action<DrumHit> Hit;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            drumVoice = GetComponent<DrumVoice>();
            properties = new MaterialPropertyBlock();
            SetColor(baseColor);
        }

        // 패드 윗면을 위에서 아래로 통과하는 지점을 보간해 빠른 스윙도 감지한다.
        public bool TryCrossing(Vector3 from, Vector3 to, Vector3 velocity,
            float minimumNormalSpeed, float minimumDirection, out float fraction)
        {
            fraction = 0;
            if (instrument == DrumType.Kick)
                return false;
            var normal = transform.up;
            var normalSpeed = -Vector3.Dot(velocity, normal);
            if (normalSpeed < minimumNormalSpeed || normalSpeed < velocity.magnitude * minimumDirection)
                return false;

            var center = transform.position;
            var previousHeight = Vector3.Dot(from - center, normal);
            var currentHeight = Vector3.Dot(to - center, normal);
            if (previousHeight <= 0 || currentHeight > 0)
                return false;

            fraction = previousHeight / (previousHeight - currentHeight);
            return (Vector3.LerpUnclamped(from, to, fraction) - center).sqrMagnitude <= radius * radius;
        }

        public bool TryPlayHit(float speed, DrumStick stick, double hitDspTime,
            Vector3? hitPosition = null, DrumHand buttonHand = DrumHand.None)
        {
            if (StageMenuPanels.PerformancePaused) return false;
            var now = Time.unscaledTime;
            // 같은 스틱의 재타격만 제한해 반대 손의 동시 타격을 허용한다.
            if (stick != null)
            {
                if (lastStickHits.TryGetValue(stick, out var previous) && now - previous < cooldown)
                    return false;
                lastStickHits[stick] = now;
            }
            else
            {
                if (now - lastButtonHit < cooldown)
                    return false;
                lastButtonHit = now;
            }

            lastHit = now;
            flashing = true;
            var strength = StrikeStrength(speed);
            if ((drumVoice == null || !drumVoice.Play(strength)) && strikeSound != null)
                audioSource.PlayOneShot(strikeSound, Mathf.Lerp(0.45f, 1f, strength) * PlayerSettings.Get(PlayerSettings.Option.Drums));
            flashColor = Color.Lerp(baseColor, hitColor, Mathf.Lerp(0.30f, 1f, strength) * PlayerSettings.Get(PlayerSettings.Option.Impact));
            SetColor(flashColor);
            Hit?.Invoke(new DrumHit(this, stick, speed, hitDspTime, hitPosition, buttonHand));
            return true;
        }

        public void SetGuided(bool highlighted)
        {
            guided = highlighted;
            if (!flashing && properties != null)
                SetColor(RestColor);
        }

        private void Update()
        {
            if (!flashing)
                return;
            var progress = Mathf.Clamp01((Time.unscaledTime - lastHit) / flashDuration);
            SetColor(Color.Lerp(flashColor, RestColor, progress));
            flashing = progress < 1;
        }

        private void SetColor(Color color)
        {
            if (surfaceRenderer == null)
                return;
            surfaceRenderer.GetPropertyBlock(properties);
            properties.SetColor(BaseColorId, color);
            surfaceRenderer.SetPropertyBlock(properties);
        }
    }
}
