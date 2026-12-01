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

        [SerializeField, Min(0.01f)] private float minimumStrikeSpeed = 0.45f;
        [SerializeField, Min(0f)] private float rearmDistance;
        [SerializeField, Range(0f, 1f)] private float directionOverride;
        public float MinimumStrikeSpeed => minimumStrikeSpeed * (instrument == DrumType.HiHat ? .4f : .75f) * PlayerSettings.Get(PlayerSettings.Option.StrikeThreshold);
        internal float RearmDistance(float stickDefault) => rearmDistance > 0f ? rearmDistance :
            stickDefault * (instrument is DrumType.Crash or DrumType.LeftCrash or DrumType.HiHat ? .62f : .78f);
        internal float DirectionThreshold(float stickDefault) => directionOverride > 0f ? directionOverride :
            stickDefault * (instrument == DrumType.HiHat ? .4f : .75f);
        internal float SurfaceRadius => radius + (instrument == DrumType.HiHat ? .08f : .035f);
        private float StrikePlaneLift => instrument == DrumType.HiHat ? .025f : .012f;
        public float HeightAboveSurface(Vector3 point) => Vector3.Dot(point - transform.position, transform.up) - StrikePlaneLift;

        public float StrikeStrength(float speed, bool button = false) => instrument == DrumType.Kick && button ? .66f : DrumVoice.Strength( speed * PlayerSettings.Get(PlayerSettings.Option.StrikeSensitivity),
            softStrikeSpeed, Mathf.Max(softStrikeSpeed + 0.1f, hardStrikeSpeed));

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock properties;
        private AudioSource audioSource;
        private DrumVoice drumVoice;
        private Color flashColor;
        private readonly System.Collections.Generic.Dictionary<DrumStick, double> lastStickHits = new();
        private float lastButtonHit = float.NegativeInfinity;
        private float lastHit = float.NegativeInfinity;
        private bool flashing;
        private bool guided;
        private float chartGuide;
        private Color RestColor => guided ? Color.Lerp(baseColor, hitColor, 0.55f) :
            Color.Lerp(baseColor, DrumPresentation.ColorFor(instrument), chartGuide);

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
            var normal = transform.up;
            var normalSpeed = -Vector3.Dot(velocity, normal);
            if (normalSpeed < minimumNormalSpeed || normalSpeed * normalSpeed < velocity.sqrMagnitude * minimumDirection * minimumDirection)
                return false;

            var center = transform.position + normal * StrikePlaneLift;
            var previousHeight = Vector3.Dot(from - center, normal);
            var currentHeight = Vector3.Dot(to - center, normal);
            if (previousHeight <= 0 || currentHeight > 0)
                return false;

            fraction = previousHeight / (previousHeight - currentHeight);
            return (Vector3.LerpUnclamped(from, to, fraction) - center).sqrMagnitude <= SurfaceRadius * SurfaceRadius;
        }

        public bool TryPlayHit(float speed, DrumStick stick, double hitDspTime,
            Vector3? hitPosition = null, DrumHand buttonHand = DrumHand.None)
        {
            if (StageMenuPanels.PerformancePaused || (StageMenuPanels.IsCalibrating && !StageMenuPanels.IsTestingDrums))
                return false;
            var now = Time.unscaledTime;
            // 스틱은 표면에서 벗어난 후 재진입해야 한다. 동일 DSP 입력은 한 번만 소비한다.
            if (stick != null)
            {
                if (lastStickHits.TryGetValue(stick, out var previous) && hitDspTime <= previous)
                    return false;
                lastStickHits[stick] = hitDspTime;
            }
            else
            {
                if (now - lastButtonHit < cooldown)
                    return false;
                lastButtonHit = now;
            }

            lastHit = now;
            flashing = true;
            var strength = StrikeStrength(speed, stick == null);
            var queued = drumVoice != null && drumVoice.Play(strength);
            if (!queued && strikeSound != null)
            {
                audioSource.PlayOneShot(strikeSound, 0.85f * Mathf.Lerp(0.45f, 1f, strength) * PlayerSettings.Get(PlayerSettings.Option.Drums));
                queued = true;
            }
#if UNITY_EDITOR
            StrikeDiagnostics.Accepted(instrument, stick != null ? stick.Hand : buttonHand, hitDspTime, speed, strength, queued);
#endif
            flashColor = Color.Lerp(baseColor, hitColor, Mathf.Lerp(0.30f, 1f, strength) * PlayerSettings.Get(PlayerSettings.Option.Impact));
            SetColor(flashColor);
            float simulatedDistance = 0f; bool simulated = false;
#if UNITY_EDITOR
            simulated = stick == null && UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.leftShiftKey.isPressed;
            if (simulated) simulatedDistance = .24f;
#endif
            Hit?.Invoke(new DrumHit(this, stick, speed, hitDspTime, hitPosition, buttonHand,
                simulatedDistance, stick == null && (simulated || speed <= 1.4f), simulatedMotion: stick == null));
            return true;
        }

        public void SetGuided(bool highlighted)
        {
            if (guided == highlighted) return;
            guided = highlighted;
            if (!flashing && properties != null)
                SetColor(RestColor);
        }

        public void SetChartGuide(float amount)
        {
            if (Mathf.Approximately(chartGuide, amount)) return;
            chartGuide = amount;
            if (!flashing && properties != null) SetColor(RestColor);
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
