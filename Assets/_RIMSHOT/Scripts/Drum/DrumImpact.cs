using UnityEngine;

namespace Rimshot
{
    public sealed class DrumImpact : MonoBehaviour
    {
        [SerializeField] private DrumPad pad;
        [SerializeField] private Transform marker;
        [SerializeField] private Transform cymbalSurface;
        [SerializeField] private FeverMode fever;
        private float feverBoost;

        private Quaternion rest;
        private float elapsed;
        private float strength;
        private bool active;

        private void Awake()
        {
            if (cymbalSurface != null)
                rest = cymbalSurface.localRotation;
        }

        private void OnEnable()
        {
            if (pad != null)
                pad.Hit += Show;
        }

        private void OnDisable()
        {
            if (pad != null)
                pad.Hit -= Show;
            ResetVisual();
        }

        private void Show(DrumHit hit)
        {
            strength = DrumVoice.Strength(hit.Instrument, hit.Speed);
            feverBoost = fever == null ? 0f : fever.ActiveIntensity;
            elapsed = 0f;
            active = true;
            if (marker != null)
            {
                marker.position = hit.Position + transform.up * 0.012f;
                marker.gameObject.SetActive(true);
            }
            UpdateVisual();
        }

        private void Update()
        {
            if (!active)
                return;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= (cymbalSurface != null ? 0.24f : 0.13f))
            {
                ResetVisual();
                return;
            }
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (marker != null)
            {
                var life = Mathf.Clamp01(elapsed / 0.11f);
                var size = Mathf.Lerp(0.028f, 0.073f, strength) * (1f + 0.65f * life) * (1f + 0.65f * feverBoost) * PlayerSettings.Get(PlayerSettings.Option.Impact);
                marker.localScale = new Vector3(size, 0.002f * (1f - life), size);
                marker.gameObject.SetActive(life < 1f);
            }
            if (cymbalSurface != null)
            {
                var angle = Mathf.Lerp(2f, 7f, strength) * Mathf.Sin(elapsed * 43f) * (1f - elapsed / 0.24f) * PlayerSettings.Get(PlayerSettings.Option.Impact);
                cymbalSurface.localRotation = rest * Quaternion.Euler(angle, 0f, angle * 0.4f);
            }
        }

        private void ResetVisual()
        {
            active = false;
            if (marker != null)
                marker.gameObject.SetActive(false);
            if (cymbalSurface != null)
                cymbalSurface.localRotation = rest;
        }
    }
}
