using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Decides at runtime which campus the player gets:
    ///  - REAL: Cesium + Google Photorealistic 3D Tiles of the actual UM campus
    ///    (Google Maps API key URL path, or Cesium ion asset 2275207).
    ///  - PROCEDURAL: blockout campus. Automatic fallback - nothing breaks.
    /// </summary>
    public class CampusWorldSwitch : MonoBehaviour
    {
        [Tooltip("Root of the Cesium georeference + tileset (created disabled by the scene builder).")]
        public GameObject cesiumRoot;

        [Tooltip("Procedural scene roots to inspect (Structures child is hidden in real mode).")]
        public string[] proceduralRootNames = { "Campus_Day_Geo", "Campus_Night_Geo" };

        [Tooltip("Also hide the Dressing layer (neon/benches) in real mode so fake props don't float over real UM.")]
        public bool hideProceduralDressing = true;

        [Tooltip("Extra exposure drop applied to the tiles' sun at night (real imagery is daytime).")]
        public bool nightGrading;

        public static bool RealCampusActive { get; private set; }

        void Awake()
        {
            var cfg = CesiumTokenConfig.LoadOrNull();
            bool wantReal = cfg != null && cfg.IsReady && cesiumRoot != null;

#if !CESIUM_UNITY
            wantReal = false;
#endif
            if (wantReal && Application.internetReachability == NetworkReachability.NotReachable)
            {
                Debug.LogWarning("[MEGATRONUS] Offline - falling back to procedural campus.");
                wantReal = false;
            }

            RealCampusActive = wantReal;

            if (wantReal)
            {
                ApplyCredentialsAndActivate(cfg);
                HideProceduralLayers();
            }
            else if (cesiumRoot != null)
            {
                cesiumRoot.SetActive(false);
            }
        }

        void ApplyCredentialsAndActivate(CesiumTokenConfig cfg)
        {
#if CESIUM_UNITY
            cesiumRoot.SetActive(true);
            foreach (var tileset in cesiumRoot.GetComponentsInChildren<CesiumForUnity.Cesium3DTileset>(true))
            {
                if (cfg.HasGoogleKey)
                {
                    tileset.tilesetSource = CesiumForUnity.CesiumDataSource.FromUrl;
                    tileset.url = string.Format(
                        "https://tile.googleapis.com/v1/3dtiles/root.json?key={0}",
                        cfg.googleMapsApiKey.Trim());
                    tileset.ionAccessToken = "";
                }
                else
                {
                    tileset.tilesetSource = CesiumForUnity.CesiumDataSource.FromCesiumIon;
                    tileset.ionAssetID = 2275207;
                    tileset.ionAccessToken = cfg.ionAccessToken;
                }

                tileset.createPhysicsMeshes = true;
                tileset.showCreditsOnScreen = true;
                tileset.maximumScreenSpaceError = nightGrading ? 14f : 10f;
                tileset.maximumCachedBytes = 1536L * 1024L * 1024L;
                tileset.enableFogCulling = false;
                tileset.preloadAncestors = true;
                tileset.preloadSiblings = true;
                tileset.forbidHoles = true;
            }

            string mode = cfg.HasGoogleKey ? "Google Map Tiles URL" : "Cesium ion 2275207";
            Debug.Log($"[MEGATRONUS] REAL UM CAMPUS streaming ({mode}).");
#endif
        }

        void HideProceduralLayers()
        {
            foreach (var rootName in proceduralRootNames)
            {
                var root = GameObject.Find(rootName);
                if (root == null) continue;

                HideChildLayer(root.transform, "Structures", keepGroundCollider: true);
                if (hideProceduralDressing)
                    HideChildLayer(root.transform, "Dressing", keepGroundCollider: false);
            }
        }

        void HideChildLayer(Transform root, string childName, bool keepGroundCollider)
        {
            var layer = root.Find(childName);
            if (layer == null) return;

            foreach (var r in layer.GetComponentsInChildren<Renderer>())
                r.enabled = false;

            foreach (var c in layer.GetComponentsInChildren<Collider>())
            {
                bool isGround = c.gameObject.name == "CampusGround";
                if (keepGroundCollider && isGround)
                {
                    c.enabled = true;
                    safetyGround = c;
                }
                else
                {
                    c.enabled = false;
                }
            }
        }

        Collider safetyGround;

        public void OnRealGroundReady()
        {
            if (safetyGround != null)
            {
                safetyGround.enabled = false;
                Debug.Log("[MEGATRONUS] Real campus terrain calibrated - walking on Google 3D Tiles now.");
            }
        }
    }
}
