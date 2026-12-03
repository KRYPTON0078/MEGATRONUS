using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cypher.Systems
{
    /// <summary>
    /// Low / Medium / High / Ultra graphics tiers persisted in PlayerPrefs. Mutates a runtime
    /// URP clone, Cesium SSE, rain density and night point-light budget.
    /// </summary>
    public static class GraphicsQuality
    {
        const string PrefKey = "megatronus_graphics_quality";

        public enum Tier { Low = 0, Medium = 1, High = 2, Ultra = 3 }

        public static Tier Current { get; private set; } = Tier.Ultra;

        public static float RainScale => Current switch
        {
            Tier.Low => 0.28f,
            Tier.Medium => 0.55f,
            Tier.High => 1f,
            _ => 1.35f,
        };

        public static float CesiumSseDay => Current switch
        {
            Tier.Low => 18f,
            Tier.Medium => 10f,
            Tier.High => 6f,
            _ => 3f,
        };

        public static float CesiumSseNight => Current switch
        {
            Tier.Low => 22f,
            Tier.Medium => 14f,
            Tier.High => 8f,
            _ => 5f,
        };

        public static int TileLoads => Current switch
        {
            Tier.Low => 12,
            Tier.Medium => 24,
            Tier.High => 32,
            _ => 48,
        };

        public static int MaxPointLights => Current switch
        {
            Tier.Low => 4,
            Tier.Medium => 10,
            Tier.High => 24,
            _ => 48,
        };

        public static float PointLightRange => Current switch
        {
            Tier.Low => 28f,
            Tier.Medium => 45f,
            Tier.High => 80f,
            _ => 140f,
        };

        public static void LoadAndApply()
        {
            int raw = PlayerPrefs.GetInt(PrefKey, (int)Tier.Ultra);
            // Migrate old saves that only knew Low/Medium/High (0-2).
            if (raw < 0 || raw > 3) raw = (int)Tier.Ultra;
            Current = (Tier)raw;
            Apply();
        }

        public static Tier Cycle()
        {
            Current = (Tier)(((int)Current + 1) % 4);
            PlayerPrefs.SetInt(PrefKey, (int)Current);
            PlayerPrefs.Save();
            Apply();
            return Current;
        }

        public static void Set(Tier tier)
        {
            Current = tier;
            PlayerPrefs.SetInt(PrefKey, (int)Current);
            PlayerPrefs.Save();
            Apply();
        }

        public static void Apply()
        {
            ApplyUrp();
            ApplyCesium();
            NightRain.Instance?.RefreshQuality();
            ApplyPointLightBudget();
            Application.targetFrameRate = Current == Tier.Ultra ? -1 : 60;
            QualitySettings.vSyncCount = 0;
        }

        static UniversalRenderPipelineAsset runtimeUrp;

        static void ApplyUrp()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            // Mutate a runtime clone so Play-mode quality tiers never dirty the project asset.
            if (runtimeUrp == null || !ReferenceEquals(GraphicsSettings.currentRenderPipeline, runtimeUrp))
            {
                runtimeUrp = Object.Instantiate(urp);
                runtimeUrp.name = urp.name + " (Runtime)";
                GraphicsSettings.defaultRenderPipeline = runtimeUrp;
                QualitySettings.renderPipeline = runtimeUrp;
            }
            urp = runtimeUrp;

            switch (Current)
            {
                case Tier.Low:
                    urp.renderScale = 0.7f;
                    urp.shadowDistance = 18f;
                    urp.mainLightShadowmapResolution = 1024;
                    urp.additionalLightsShadowmapResolution = 512;
                    urp.maxAdditionalLightsCount = 2;
                    urp.shadowCascadeCount = 1;
                    urp.msaaSampleCount = 1;
                    break;
                case Tier.Medium:
                    urp.renderScale = 0.85f;
                    urp.shadowDistance = 40f;
                    urp.mainLightShadowmapResolution = 2048;
                    urp.additionalLightsShadowmapResolution = 1024;
                    urp.maxAdditionalLightsCount = 4;
                    urp.shadowCascadeCount = 2;
                    urp.msaaSampleCount = 1;
                    break;
                case Tier.High:
                    urp.renderScale = 1f;
                    urp.shadowDistance = 70f;
                    urp.mainLightShadowmapResolution = 4096;
                    urp.additionalLightsShadowmapResolution = 2048;
                    urp.maxAdditionalLightsCount = 8;
                    urp.shadowCascadeCount = 4;
                    urp.msaaSampleCount = 1;
                    break;
                default: // Ultra
                    urp.renderScale = 1.25f;
                    urp.shadowDistance = 150f;
                    urp.mainLightShadowmapResolution = 4096;
                    urp.additionalLightsShadowmapResolution = 2048;
                    urp.maxAdditionalLightsCount = 16;
                    urp.shadowCascadeCount = 4;
                    urp.msaaSampleCount = 1;
                    break;
            }
        }

        static void ApplyCesium()
        {
#if CESIUM_UNITY
            bool night = Object.FindAnyObjectByType<CampusWorldSwitch>() is { nightGrading: true };
            float sse = night ? CesiumSseNight : CesiumSseDay;
            foreach (var tileset in Object.FindObjectsByType<CesiumForUnity.Cesium3DTileset>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                tileset.maximumScreenSpaceError = sse;
                tileset.maximumSimultaneousTileLoads = (uint)TileLoads;
            }
#endif
        }

        /// <summary>Keeps the N closest non-directional lights near the player; rest stay off.</summary>
        public static void ApplyPointLightBudget()
        {
            var player = Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
            Vector3 origin = player != null ? player.transform.position
                : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);

            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var scored = new System.Collections.Generic.List<(Light light, float dist)>(lights.Length);
            foreach (var l in lights)
            {
                if (l == null || l.type == LightType.Directional) continue;
                float d = (l.transform.position - origin).sqrMagnitude;
                scored.Add((l, d));
            }
            scored.Sort((a, b) => a.dist.CompareTo(b.dist));

            float rangeSq = PointLightRange * PointLightRange;
            int kept = 0;
            for (int i = 0; i < scored.Count; i++)
            {
                var l = scored[i].light;
                bool near = scored[i].dist <= rangeSq;
                bool on = near && kept < MaxPointLights;
                if (on) kept++;
                if (l.enabled != on) l.enabled = on;
                if (on && Current != Tier.Ultra) l.shadows = LightShadows.None;
            }
        }
    }
}
