using UnityEngine;
using Cypher.Systems;
#if CESIUM_UNITY
using CesiumForUnity;
using Unity.Mathematics;
#endif

namespace Cypher.EditorTools
{
    /// <summary>
    /// Places the real University of Macau campus into a scene:
    /// CesiumGeoreference at the exact UM Hengqin origin + Google Photorealistic 3D Tiles
    /// (URL + Google key when present, else Cesium ion asset 2275207) with physics meshes.
    /// </summary>
    public static class CesiumWorldBuilder
    {
        // Exact UM Hengqin campus origin (central axis).
        public const double UmLatitude = 22.12558;
        public const double UmLongitude = 113.54624;
        public const double UmHeight = 20.0; // ellipsoid start; CesiumGroundCalibrator locks to y=0

        /// <summary>
        /// Yaw (degrees) applied to the Cesium georeference so the campus central
        /// axis faces the Hengqin bay / One Oasis waterfront. Cesium uses ESU
        /// (+X east, +Y up, +Z south); ~90° swings the mall toward the bay.
        /// </summary>
        public const float BayFacingYawDegrees = 90f;

        // Landmark lat/lon (WGS84) — OSM / UM campus map cross-check.
        // Library (E2) south of central axis; Admin (N6) north; FST (E11) east spine.
        public const double LibraryLat = 22.12447;
        public const double LibraryLon = 113.54582;
        public const double AdminN6Lat = 22.12705;
        public const double AdminN6Lon = 113.54655;
        public const double FstE11Lat = 22.12515;
        public const double FstE11Lon = 113.54855;
        public const double PlazaLat = 22.12535;
        public const double PlazaLon = 113.54615;
        public const double SeloLat = 22.12390;
        public const double SeloLon = 113.54624;
        public const double SpawnDayLat = 22.12550;
        public const double SpawnDayLon = 113.54620;
        public const double SpawnNightLat = 22.12558;
        public const double SpawnNightLon = 113.54624;

        public const long GoogleTilesIonAssetId = 2275207;
        public const string GoogleTilesUrlTemplate =
            "https://tile.googleapis.com/v1/3dtiles/root.json?key={0}";

        public static bool ReadyToBuild()
        {
#if CESIUM_UNITY
            var cfg = CesiumCampusSetup.GetOrCreateConfig();
            return cfg.IsReady;
#else
            return false;
#endif
        }

        /// <summary>
        /// Adds the Cesium world (disabled until CampusWorldSwitch activates it at runtime).
        /// Returns the switch GameObject, or null if Cesium package is not compiled in.
        /// </summary>
        public static GameObject AddRealCampus(bool night)
        {
#if CESIUM_UNITY
            var cfg = CesiumCampusSetup.GetOrCreateConfig();

            var root = new GameObject("RealCampus_Cesium");
            var georef = root.AddComponent<CesiumGeoreference>();
            georef.SetOriginLongitudeLatitudeHeight(UmLongitude, UmLatitude, UmHeight);
            // Orient so the central axis faces the bay / One Oasis waterfront.
            root.transform.rotation = Quaternion.Euler(0f, BayFacingYawDegrees, 0f);
            root.AddComponent<CesiumGroundCalibrator>();

            var tilesGo = new GameObject("UM_GoogleTiles");
            tilesGo.transform.SetParent(root.transform, false);
            var tileset = tilesGo.AddComponent<Cesium3DTileset>();
            ConfigureTileset(tileset, cfg, night);

            // RC labels globe-anchored to the georeference (see AnchorAt).
            UmResidentialCollegePlacer.PlaceAll();

            // Start active when credentials exist — CampusWorldSwitch still owns hide/show.
            root.SetActive(cfg.IsReady);

            var switchGo = new GameObject("CampusWorldSwitch");
            var sw = switchGo.AddComponent<CampusWorldSwitch>();
            sw.cesiumRoot = root;
            sw.nightGrading = night;
            sw.hideProceduralDressing = true; // no fake cubes over real UM

            string mode = cfg.HasGoogleKey ? "URL (Google Map Tiles API)" : "ion asset 2275207";
            Debug.Log($"[MEGATRONUS] Real UM campus placed at origin " +
                      $"lat={UmLatitude}, lon={UmLongitude}, h={UmHeight} | yaw={BayFacingYawDegrees} | tileset={mode}");

            return switchGo;
#else
            return null;
#endif
        }

#if CESIUM_UNITY
        public static void ConfigureTileset(Cesium3DTileset tileset, CesiumTokenConfig cfg, bool night)
        {
            if (cfg.HasGoogleKey)
            {
                tileset.tilesetSource = CesiumDataSource.FromUrl;
                tileset.url = string.Format(GoogleTilesUrlTemplate, cfg.googleMapsApiKey.Trim());
                tileset.ionAccessToken = "";
            }
            else
            {
                tileset.tilesetSource = CesiumDataSource.FromCesiumIon;
                tileset.ionAssetID = GoogleTilesIonAssetId;
                tileset.ionAccessToken = cfg.ionAccessToken ?? "";
            }

            tileset.createPhysicsMeshes = true;
            // Lower SSE = more detail across the whole Hengqin campus (not a tiny patch).
            tileset.maximumScreenSpaceError = night ? 14f : 10f;
            tileset.enableFrustumCulling = true;
            tileset.enableFogCulling = false; // keep distant campus buildings loaded
            tileset.showCreditsOnScreen = true;
            tileset.maximumCachedBytes = 1536L * 1024L * 1024L; // 1.5 GB
            tileset.preloadAncestors = true;
            tileset.preloadSiblings = true;
            tileset.forbidHoles = true;
        }
#endif

        /// <summary>
        /// Parents <paramref name="go"/> under the Cesium georeference and pins it to
        /// WGS84 lon/lat/height so it stays on the real campus when tiles stream in.
        /// Pass keepAnchor=false for moving CharacterControllers (place once, then free).
        /// </summary>
        public static void AnchorAt(GameObject go, double latitude, double longitude,
            double heightMeters = 1.5, bool keepAnchor = true)
        {
            if (go == null) return;
#if CESIUM_UNITY
            var georef = Object.FindFirstObjectByType<CesiumGeoreference>(FindObjectsInactive.Include);
            if (georef == null) return;

            go.transform.SetParent(georef.transform, true);

            var anchor = go.GetComponent<CesiumGlobeAnchor>();
            if (anchor == null)
                anchor = go.AddComponent<CesiumGlobeAnchor>();

            // longitudeLatitudeHeight is (lon, lat, height) in degrees / meters.
            anchor.longitudeLatitudeHeight = new double3(longitude, latitude, heightMeters);

            if (!keepAnchor)
                Object.DestroyImmediate(anchor);
#endif
        }

        /// <summary>Anchor using a landmark name from the UM constant table.</summary>
        public static void AnchorLandmark(GameObject go, UmLandmark landmark,
            double heightMeters = 1.5, bool keepAnchor = true)
        {
            GetLandmark(landmark, out double lat, out double lon);
            AnchorAt(go, lat, lon, heightMeters, keepAnchor);
        }

        public static void GetLandmark(UmLandmark landmark, out double lat, out double lon)
        {
            switch (landmark)
            {
                case UmLandmark.Library: lat = LibraryLat; lon = LibraryLon; break;
                case UmLandmark.AdminN6: lat = AdminN6Lat; lon = AdminN6Lon; break;
                case UmLandmark.FstE11: lat = FstE11Lat; lon = FstE11Lon; break;
                case UmLandmark.Plaza: lat = PlazaLat; lon = PlazaLon; break;
                case UmLandmark.Selo: lat = SeloLat; lon = SeloLon; break;
                case UmLandmark.SpawnDay: lat = SpawnDayLat; lon = SpawnDayLon; break;
                case UmLandmark.SpawnNight: lat = SpawnNightLat; lon = SpawnNightLon; break;
                default: lat = UmLatitude; lon = UmLongitude; break;
            }
        }
    }

    public enum UmLandmark
    {
        Origin,
        Library,
        AdminN6,
        FstE11,
        Plaza,
        Selo,
        SpawnDay,
        SpawnNight,
    }
}
