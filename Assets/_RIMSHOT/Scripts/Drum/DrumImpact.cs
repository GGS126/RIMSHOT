using UnityEngine;

namespace Rimshot
{
    public sealed class DrumImpact : MonoBehaviour
    {
        [SerializeField] private DrumPad pad;
        [SerializeField] private Transform marker;
        [SerializeField] private Transform cymbalSurface;
        [SerializeField] private Transform headVisual;
        [SerializeField] private FeverMode fever;
        [SerializeField] private BossBattle battle;

        internal Material MarkerMaterial => marker != null && marker.TryGetComponent<Renderer>(out var renderer)
            ? renderer.sharedMaterial : null;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Renderer markerRenderer;
        private MaterialPropertyBlock markerProperties;
        private Color markerTint;
        private ParticleSystem hitSparks;
        private Material sparkMaterial;
        private bool isSnare;
        private bool isCrash;
        private Quaternion rest;
        private Vector3 headRest;
        private Vector2 tilt;
        private Vector2 tiltSpeed;
        private float headOffset;
        private float headSpeed;
        private float elapsed;
        private float strength;
        private float feverBoost;
        private bool active;

        private void Awake()
        {
            isSnare = pad != null && pad.Instrument == DrumType.Snare;
            isCrash = pad != null && pad.Instrument is DrumType.Crash or DrumType.LeftCrash;
            if (marker != null && marker.TryGetComponent(out markerRenderer))
            {
                markerProperties = new MaterialPropertyBlock();
                markerRenderer.GetPropertyBlock(markerProperties);
            }
            if (cymbalSurface != null) rest = cymbalSurface.localRotation;
            if (headVisual != null) headRest = headVisual.localPosition;
            if (isSnare || isCrash || pad?.Instrument is DrumType.Tom1 or DrumType.Tom2)
                CreateHitSparks();
        }

        private void OnEnable()
        {
            if (pad != null) pad.Hit += Show;
            if (battle != null) battle.Restarted += ResetVisual;
        }

        private void OnDisable()
        {
            if (pad != null) pad.Hit -= Show;
            if (battle != null) battle.Restarted -= ResetVisual;
            if (hitSparks != null) hitSparks.Clear();
            ResetVisual();
        }

        private void Show(DrumHit hit)
        {
            strength = hit.Strength;
            feverBoost = fever == null ? 0f : fever.ActiveIntensity;
            var amount = PlayerSettings.Get(PlayerSettings.Option.Impact);
            elapsed = 0f;
            active = true;

            if (cymbalSurface != null)
            {
                var point = transform.InverseTransformPoint(hit.Position);
                var direction = new Vector2(point.z, -point.x);
                if (direction.sqrMagnitude < .00001f) direction = new Vector2(1f, .26f);
                var impulse = Mathf.Lerp(62f, 410f, strength) * amount;
                if (pad.Instrument == DrumType.HiHat) impulse *= .46f;
                if (isCrash) impulse *= Mathf.Lerp(.78f, 1.13f, strength);
                tiltSpeed = Vector2.ClampMagnitude(tiltSpeed + direction.normalized * impulse, 510f);
            }
            if (headVisual != null)
            {
                var impulse = Mathf.Lerp(.055f, isSnare ? .46f : .39f, strength);
                headSpeed = Mathf.Max(-.48f, headSpeed - impulse * amount);
            }
            if (hit.Stick != null) hit.Stick.ShowImpact(strength * amount);

            if (marker != null)
            {
                marker.position = hit.Position + transform.up * .008f;
                var instrumentColor = DrumPresentation.ColorFor(hit.Instrument);
                markerTint = Color.Lerp(instrumentColor, Color.white, .12f + .5f * strength);
                marker.gameObject.SetActive(amount > 0f);
            }
            UpdateMarker();
            if (hitSparks != null && amount > 0f && strength >= .55f)
            {
                hitSparks.transform.SetPositionAndRotation(hit.Position + transform.up * .014f,
                    Quaternion.LookRotation(transform.up, transform.forward));
                hitSparks.Emit(new ParticleSystem.EmitParams
                {
                    startColor = DrumPresentation.ColorFor(hit.Instrument),
                    startSize = Mathf.Lerp(.018f, isCrash ? .055f : .04f, strength) * amount
                }, isCrash ? 6 : 4);
            }
        }

        private void CreateHitSparks()
        {
            var texture = Resources.Load<Texture2D>("LocalCartoonFx/DrumSpark");
            var shader = Resources.Load<Shader>("RimshotDrumSpark");
            if (texture == null || shader == null) return;

            var effect = new GameObject("Drum Hit Sparks");
            effect.SetActive(false);
            effect.transform.SetParent(transform, false);
            hitSparks = effect.AddComponent<ParticleSystem>();
            var settings = hitSparks.main;
            settings.playOnAwake = false;
            settings.loop = false;
            settings.simulationSpace = ParticleSystemSimulationSpace.World;
            settings.maxParticles = 24;
            settings.startLifetime = new ParticleSystem.MinMaxCurve(.08f, .17f);
            settings.startSpeed = new ParticleSystem.MinMaxCurve(.22f, .65f);
            settings.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            var emission = hitSparks.emission;
            emission.enabled = false;
            var shape = hitSparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 68f;
            shape.radius = .006f;
            var fade = hitSparks.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(.8f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            sparkMaterial = new Material(shader) { mainTexture = texture };
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sparkMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            effect.SetActive(true);
        }

        private void OnDestroy()
        {
            if (sparkMaterial != null) Destroy(sparkMaterial);
        }

        private void Update()
        {
            if (!active || StageMenuPanels.PerformancePaused) return;
            AdvanceVisual(Time.unscaledDeltaTime);
        }

        private void AdvanceVisual(float delta)
        {
            elapsed += delta;
            if (cymbalSurface != null)
            {
                var hiHat = pad.Instrument == DrumType.HiHat;
                var x = tilt.x;
                var y = tilt.y;
                var speedX = tiltSpeed.x;
                var speedY = tiltSpeed.y;
                AdvanceSpring(ref x, ref speedX, delta, hiHat ? 47f : 32f, hiHat ? 19f : isCrash ? 6.8f : 8f);
                AdvanceSpring(ref y, ref speedY, delta, hiHat ? 47f : 32f, hiHat ? 19f : isCrash ? 6.8f : 8f);
                tilt = Vector2.ClampMagnitude(new Vector2(x, y), hiHat ? 4f : 11f);
                tiltSpeed = new Vector2(speedX, speedY);
                cymbalSurface.localRotation = rest * Quaternion.Euler(tilt.x, 0f, tilt.y);
            }
            if (headVisual != null)
            {
                AdvanceSpring(ref headOffset, ref headSpeed, delta, isSnare ? 105f : 82f, isSnare ? 34f : 24f);
                headVisual.localPosition = headRest + Vector3.up * Mathf.Clamp(headOffset, -.006f, .003f);
            }

            UpdateMarker();
            if (elapsed >= .8f || (elapsed > .18f && tilt.sqrMagnitude < .004f &&
                tiltSpeed.sqrMagnitude < .16f && Mathf.Abs(headSpeed) < .003f))
                ResetVisual();
        }

        // An analytic damped oscillator keeps the response stable across different frame rates.
        private static void AdvanceSpring(ref float position, ref float velocity, float dt, float rate, float damping)
        {
            var fade = Mathf.Exp(-damping * dt);
            var sine = Mathf.Sin(rate * dt);
            var cosine = Mathf.Cos(rate * dt);
            var cross = (velocity + damping * position) / rate;
            var next = (position * cosine + cross * sine) * fade;
            velocity = (-position * rate * sine + cross * rate * cosine) * fade - damping * next;
            position = next;
        }

        private void UpdateMarker()
        {
            if (marker == null) return;
            var duration = isSnare ? Mathf.Lerp(.055f, .105f, strength) :
                isCrash ? Mathf.Lerp(.085f, .18f, strength) : Mathf.Lerp(.075f, .15f, strength);
            var life = Mathf.Clamp01(elapsed / duration);
            var amount = PlayerSettings.Get(PlayerSettings.Option.Impact);
            if (life >= 1f || amount <= 0f)
            {
                if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                return;
            }
            var spread = 1f - (1f - life) * (1f - life);
            var size = Mathf.Lerp(.031f, cymbalSurface != null ? .16f : .10f, strength) *
                (1f + (isCrash ? .7f : isSnare ? .32f : .55f) * spread) * (1f + .3f * feverBoost) * amount;
            marker.localScale = new Vector3(size, 1f, size);
            if (markerRenderer != null)
            {
                var brightness = Mathf.Lerp(.77f + .23f * strength, .14f, spread);
                markerProperties.SetColor(BaseColor, markerTint * brightness);
                markerRenderer.SetPropertyBlock(markerProperties);
            }
        }

        private void ResetVisual()
        {
            active = false;
            tilt = tiltSpeed = Vector2.zero;
            headOffset = headSpeed = 0f;
            if (marker != null) marker.gameObject.SetActive(false);
            if (cymbalSurface != null) cymbalSurface.localRotation = rest;
            if (headVisual != null) headVisual.localPosition = headRest;
        }
    }
}
