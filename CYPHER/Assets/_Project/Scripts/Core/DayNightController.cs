using UnityEngine;
using UnityEngine.Rendering;
using Cypher.Core;

namespace Cypher.Core
{
    /// <summary>
    /// Swaps day/night look: sun intensity + URP Volume profiles (cyber-mystic night).
    /// Wire DayVolume / NightVolume assets in the Inspector after first Unity open.
    /// </summary>
    public class DayNightController : MonoBehaviour
    {
        [Header("Lighting")]
        [SerializeField] Light sunLight;
        [SerializeField] float dayIntensity = 1.0f;
        [SerializeField] float nightIntensity = 0.05f;

        [Header("URP Volumes")]
        [SerializeField] Volume dayVolume;
        [SerializeField] Volume nightVolume;

        [Header("Fog (legacy RenderSettings fallback)")]
        [SerializeField] Color dayFog = new Color(0.75f, 0.8f, 0.85f);
        [SerializeField] Color nightFog = new Color(0.02f, 0.05f, 0.12f);
        [SerializeField] float dayFogDensity = 0.002f;
        [SerializeField] float nightFogDensity = 0.02f;

        void OnEnable()
        {
            if (GameState.Instance != null)
                GameState.Instance.PeriodChanged += OnPeriodChanged;
        }

        void OnDisable()
        {
            if (GameState.Instance != null)
                GameState.Instance.PeriodChanged -= OnPeriodChanged;
        }

        void Start()
        {
            if (GameState.Instance != null)
                Apply(GameState.Instance.CurrentPeriod);
        }

        void OnPeriodChanged(PlayPeriod period) => Apply(period);

        public void Apply(PlayPeriod period)
        {
            bool night = period == PlayPeriod.Night;

            if (sunLight != null)
                sunLight.intensity = night ? nightIntensity : dayIntensity;

            if (dayVolume != null)
                dayVolume.weight = night ? 0f : 1f;
            if (nightVolume != null)
                nightVolume.weight = night ? 1f : 0f;

            RenderSettings.fog = true;
            RenderSettings.fogColor = night ? nightFog : dayFog;
            RenderSettings.fogDensity = night ? nightFogDensity : dayFogDensity;
        }
    }
}
