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
        // UM Hengqin origin: on Central Avenue (OSM way 655222191) beside the E22 fountain,
        // which is also the centroid of the campus boundary (OSM relation 20002113).
        public const double UmLatitude = 22.12843;
        public const double UmLongitude = 113.54375;
        // WGS84 ellipsoid height of the Central Avenue ground (measured from the streamed tiles),
        // so Unity y=0 is the real campus ground and the OSM campus sits on it without a runtime shift.
        public const double UmHeight = -3.0;

        /// <summary>
        /// Yaw (degrees) applied to the Cesium georeference. Cesium for Unity is EUN
        /// (+X east, +Y up, +Z north) and Central Avenue runs due north-south, so 0
        /// keeps the avenue on the Z axis with N6 straight ahead of the spawn.
        /// </summary>
        public const float BayFacingYawDegrees = 0f;

        // Landmark lat/lon (WGS84) from OSM footprints and footways (Data/UM_OSM.json).
        // Points sit on open walkways in front of each building, not on its roof.
        public const double LibraryLat = 22.13004;     // E2, west door on Interdisciplinarity St
        public const double LibraryLon = 113.54452;
        public const double AdminN6Lat = 22.13320;     // N6, north end of Central Avenue
        public const double AdminN6Lon = 113.54423;
        public const double CaseFileLat = 22.13326;
        public const double CaseFileLon = 113.54404;
        public const double FstE11Lat = 22.13236;      // E11, east face on Central Avenue
        public const double FstE11Lon = 113.54398;
        public const double BossDoorLat = 22.13262;
        public const double BossDoorLon = 113.54392;
        public const double GruaLat = 22.13186;        // lawn south-east of E11
        public const double GruaLon = 113.54412;
        public const double PlazaLat = 22.12866;       // E22 fountain plaza
        public const double PlazaLon = 113.54360;
        public const double SeloLat = 22.13004;        // great lawn east of the Library
        public const double SeloLon = 113.54585;
        public const double ExtractRcLat = 22.12840;   // Alumni Avenue, Cheng Yu Tung College (W23)
        public const double ExtractRcLon = 113.54262;
        public const double SpawnDayLat = 22.132144;   // Central Avenue footway (OSM way 828005751), 120 m south of N6
        public const double SpawnDayLon = 113.543981;
        public const double SpawnNightLat = 22.12843;
        public const double SpawnNightLon = 113.54377;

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
            // Scenes are committed: credentials are injected at runtime by CampusWorldSwitch,
            // which also activates the tileset once the token is in place.
            tileset.ionAccessToken = "";
            tileset.url = "";
            ClipCampus(root, tilesGo);
            tilesGo.SetActive(false);

            // RC labels globe-anchored to the georeference (see AnchorAt).
            UmResidentialCollegePlacer.PlaceAll();

            // Start active when credentials exist — CampusWorldSwitch still owns hide/show.
            root.SetActive(cfg.IsReady);

            var switchGo = new GameObject("CampusWorldSwitch");
            var sw = switchGo.AddComponent<CampusWorldSwitch>();
            sw.cesiumRoot = root;
            sw.nightGrading = night;
            sw.hideProceduralDressing = false; // keep Poly Haven trees with Cesium horizon

            string mode = cfg.HasGoogleKey ? "URL (Google Map Tiles API)" : "ion asset 2275207";
            Debug.Log($"[MEGATRONUS] Real UM campus placed at origin " +
                      $"lat={UmLatitude}, lon={UmLongitude}, h={UmHeight} | yaw={BayFacingYawDegrees} | tileset={mode}");

            return switchGo;
#else
            return null;
#endif
        }

#if CESIUM_UNITY
        /// <summary>
        /// Google tiles over Hengqin are flat imagery, so they are cut away inside the UM
        /// boundary where the OSM campus provides the real ground and buildings.
        /// </summary>
        static void ClipCampus(GameObject georefRoot, GameObject tilesGo)
        {
            var boundary = UmOsmCampusBuilder.LoadBoundary();
            if (boundary.Count < 3) return;

            var polyGo = new GameObject("UM_CampusClip");
            polyGo.transform.SetParent(georefRoot.transform, false);
            // Adding the polygon seeds a default 200 m square spline, so write the knots afterwards.
            var polygon = polyGo.AddComponent<CesiumCartographicPolygon>();
            var container = polyGo.GetComponent<UnityEngine.Splines.SplineContainer>();
            var spline = container.Spline;
            spline.Clear();
            foreach (var p in boundary)
                spline.Add(new UnityEngine.Splines.BezierKnot(new float3(p.x, 0f, p.y)),
                    UnityEngine.Splines.TangentMode.Linear);
            spline.Closed = true;

            var overlay = tilesGo.AddComponent<CesiumPolygonRasterOverlay>();
            overlay.polygons = new System.Collections.Generic.List<CesiumCartographicPolygon> { polygon };
            overlay.invertSelection = false;
            overlay.excludeSelectedTiles = true;
        }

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

            // Visual only: the OSM campus (UmOsmCampusBuilder) is the walkable ground.
            tileset.createPhysicsMeshes = false;
            // Lower SSE = more detail across the whole Hengqin campus (not a tiny patch).
            tileset.maximumScreenSpaceError = night ? 8f : 6f;
            tileset.enableFrustumCulling = false;
            tileset.enableFogCulling = false; // keep distant campus buildings loaded
            tileset.showCreditsOnScreen = true;
            tileset.maximumCachedBytes = 4096L * 1024L * 1024L; // 4 GB
            tileset.maximumSimultaneousTileLoads = 32;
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
            double heightMeters = 1.5, bool keepAnchor = true,
            SnapToRealGround.Surface surface = SnapToRealGround.Surface.Ground)
        {
            if (go == null) return;
#if CESIUM_UNITY
            var georef = Object.FindFirstObjectByType<CesiumGeoreference>(FindObjectsInactive.Include);
            if (georef == null) return;

            go.transform.SetParent(georef.transform, true);

            var anchor = go.GetComponent<CesiumGlobeAnchor>();
            if (anchor == null)
                anchor = go.AddComponent<CesiumGlobeAnchor>();

            // longitudeLatitudeHeight is (lon, lat, ellipsoid height); heightMeters is above the campus ground.
            anchor.longitudeLatitudeHeight = new double3(longitude, latitude, UmHeight + heightMeters);

            if (!keepAnchor)
            {
                Object.DestroyImmediate(anchor);
                return;
            }

            // Ellipsoid height is only a first guess; the real tile surface decides at runtime.
            if (!go.TryGetComponent<SnapToRealGround>(out var snap)) snap = go.AddComponent<SnapToRealGround>();
            snap.surface = surface;
            snap.heightOffset = (float)heightMeters;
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
                case UmLandmark.CaseFileN6: lat = CaseFileLat; lon = CaseFileLon; break;
                case UmLandmark.BossDoorE11: lat = BossDoorLat; lon = BossDoorLon; break;
                case UmLandmark.GruaE11: lat = GruaLat; lon = GruaLon; break;
                case UmLandmark.ExtractRc: lat = ExtractRcLat; lon = ExtractRcLon; break;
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
        CaseFileN6,
        BossDoorE11,
        GruaE11,
        ExtractRc,
        SpawnDay,
        SpawnNight,
    }
}
