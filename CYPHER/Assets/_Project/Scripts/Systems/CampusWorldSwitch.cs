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

        [Tooltip("Procedural scene roots to inspect (Structures/Dressing children are hidden in real mode).")]
        public string[] proceduralRootNames = { "Campus_Day_Geo", "Campus_Night_Geo", "UM_OSM_Campus" };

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
                // Structures stay visible until tiles calibrate (walkable fallback). Dressing
                // (dense OSM props) hides immediately so it never fights Cesium for GPU time.
                ApplyCredentialsAndActivate(cfg);
                HideDressingOnly();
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
            // The OSM campus is the walkable world; tiles only need physics without it.
            bool tilePhysics = FindFirstObjectByType<UmOsmCampus>(FindObjectsInactive.Include) == null;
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

                tileset.createPhysicsMeshes = tilePhysics;
                tileset.showCreditsOnScreen = true;
                tileset.maximumScreenSpaceError = nightGrading
                    ? GraphicsQuality.CesiumSseNight
                    : GraphicsQuality.CesiumSseDay;
                tileset.maximumCachedBytes = 4096L * 1024L * 1024L;
                tileset.maximumSimultaneousTileLoads = (uint)(GraphicsQuality.Current == GraphicsQuality.Tier.Low ? 12 : 32);
                tileset.enableFogCulling = false;
                // Keep physics ground behind the camera too, so NPCs and markers there never lose their floor.
                tileset.enableFrustumCulling = false;
                tileset.preloadAncestors = true;
                tileset.preloadSiblings = true;
                tileset.forbidHoles = true;
                tileset.gameObject.SetActive(true);
            }

            string mode = cfg.HasGoogleKey ? "Google Map Tiles URL" : "Cesium ion 2275207";
            Debug.Log($"[MEGATRONUS] REAL UM CAMPUS streaming ({mode}).");
#endif
        }

        System.Collections.Generic.List<GameObject> ProceduralRoots()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            var list = new System.Collections.Generic.List<GameObject>();
            void Add(GameObject go)
            {
                if (go == null || !seen.Add(go.GetInstanceID())) return;
                list.Add(go);
            }
            if (proceduralRootNames != null)
                foreach (var rootName in proceduralRootNames)
                    Add(GameObject.Find(rootName));
            Add(GameObject.Find("UM_OSM_Campus"));
            return list;
        }

        void HideDressingOnly()
        {
            if (!hideProceduralDressing) return;
            foreach (var root in ProceduralRoots())
                HideChildLayer(root.transform, "Dressing", keepGroundCollider: false);
        }

        void HideProceduralLayers()
        {
            foreach (var root in ProceduralRoots())
            {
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

            foreach (var light in layer.GetComponentsInChildren<Light>())
                light.enabled = false;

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
        bool groundReady;
        float realStartTime;

        [Tooltip("Seconds to wait for the tiles to calibrate before warning that streaming is stuck.")]
        public float streamTimeout = 45f;

        void Start()
        {
            realStartTime = Time.unscaledTime;
            // Awake can race the OSM campus spawn; hide dense Dressing again once the hierarchy is up.
            if (RealCampusActive)
                HideDressingOnly();
        }

        void Update()
        {
            if (!RealCampusActive || groundReady || streamTimeout <= 0f) return;
            if (Time.unscaledTime - realStartTime < streamTimeout) return;
            streamTimeout = 0f;
            Debug.LogWarning("[MEGATRONUS] Google 3D Tiles did not calibrate in time - keeping the procedural campus visible.");
        }

        public void OnRealGroundReady()
        {
            groundReady = true;
            HideProceduralLayers();
            // Cesium rebuilds tile colliders as tiles refine; an invisible backstop just under
            // the real ground stops characters dropping through during those swaps.
            if (safetyGround != null)
            {
                safetyGround.enabled = true;
                safetyGround.transform.position += Vector3.down * 0.4f;
            }
            Debug.Log("[MEGATRONUS] Real campus terrain calibrated - walking on Google 3D Tiles now.");
        }
    }
}
