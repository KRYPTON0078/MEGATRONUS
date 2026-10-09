using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Decides when the real UM campus is ready to walk on, then snaps Krypton (and other
    /// CharacterControllers) onto it.
    ///  - With the OSM campus present, the georeference height is fixed to the measured
    ///    ground (CesiumWorldBuilder.UmHeight), tiles are visual only, and the campus is
    ///    ready once the tiles have mostly streamed in.
    ///  - Without it, the streamed tile physics are sampled and shifted so ground sits at y=0.
    /// </summary>
    public class CesiumGroundCalibrator : MonoBehaviour
    {
        public int passesToLock = 3;
        public float interval = 0.7f;
        public float sampleRadius = 24f;

        [Tooltip("OSM campus mode: tile load progress (0-100) that counts as streamed in.")]
        public float readyProgress = 60f;
        [Tooltip("OSM campus mode: reveal the campus after this many seconds even if tiles are slow.")]
        public float readyTimeout = 20f;

        [Tooltip("Characters this far below the ground are put back on the nearest real surface.")]
        public float fallRecoveryDepth = 30f;

        int successfulPasses;
        float timer, recoveryTimer, startTime;
        bool locked;
        CampusWorldSwitch worldSwitch;
#if CESIUM_UNITY
        CesiumForUnity.Cesium3DTileset tileset;
#endif

        public static bool GroundLocked { get; private set; }
        public static Transform TilesRoot { get; private set; }

        void Awake()
        {
            GroundLocked = false;
            TilesRoot = transform;
        }

        void Start()
        {
            worldSwitch = FindFirstObjectByType<CampusWorldSwitch>();
            startTime = Time.unscaledTime;
#if CESIUM_UNITY
            tileset = GetComponentInChildren<CesiumForUnity.Cesium3DTileset>(true);
#endif
        }

        void Update()
        {
            if (locked)
            {
                RecoverFallenActors();
                return;
            }
            if (!CampusWorldSwitch.RealCampusActive) return;

            timer += Time.unscaledDeltaTime;
            if (timer < interval) return;
            timer = 0f;

            if (FindFirstObjectByType<UmOsmCampus>() != null)
            {
                if (TilesStreamed() || Time.unscaledTime - startTime > readyTimeout)
                    Lock();
                return;
            }

            if (!TrySampleTileGroundY(out float bestY))
                return;

            if (Mathf.Abs(bestY) > 0.08f)
            {
                transform.position -= new Vector3(0f, bestY, 0f);
                successfulPasses = 1;
            }
            else
            {
                successfulPasses++;
            }

            if (successfulPasses >= passesToLock)
                Lock();
        }

        bool TilesStreamed()
        {
#if CESIUM_UNITY
            return tileset != null && tileset.isActiveAndEnabled && tileset.ComputeLoadProgress() >= readyProgress;
#else
            return true;
#endif
        }

        void Lock()
        {
            locked = true;
            GroundLocked = true;
            SnapActorsToGround();
            if (worldSwitch != null) worldSwitch.OnRealGroundReady();
        }

        bool TrySampleTileGroundY(out float bestY)
        {
            bestY = float.PositiveInfinity;
            Vector3[] origins =
            {
                new Vector3(0f, 400f, 0f),
                new Vector3(sampleRadius, 400f, 0f),
                new Vector3(-sampleRadius, 400f, 0f),
                new Vector3(0f, 400f, sampleRadius),
                new Vector3(0f, 400f, -sampleRadius),
                new Vector3(sampleRadius * 0.7f, 400f, sampleRadius * 0.7f),
                new Vector3(-sampleRadius * 0.7f, 400f, -sampleRadius * 0.7f),
                new Vector3(sampleRadius * 1.5f, 400f, 0f),
                new Vector3(-sampleRadius * 1.5f, 400f, 0f),
            };

            bool found = false;
            foreach (var o in origins)
            {
                foreach (var hit in Physics.RaycastAll(o, Vector3.down, 800f))
                {
                    if (!IsTileSurface(hit.collider) || hit.point.y >= bestY) continue;
                    bestY = hit.point.y;
                    found = true;
                }
            }
            return found;
        }

        void SnapActorsToGround()
        {
            foreach (var cc in FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
            {
                if (!RealGround.TrySample(cc.transform.position, top: false, out float ground)) continue;
                Place(cc, ground + 0.05f);
            }
            Debug.Log("[MEGATRONUS] Ground ready + actors snapped to the real UM campus.");
        }

        /// <summary>Cesium tile physics meshes only (not gameplay colliders parented under the georeference).</summary>
        public static bool IsTileSurface(Collider c)
        {
            return c is MeshCollider && TilesRoot != null && c.transform.IsChildOf(TilesRoot);
        }

        void RecoverFallenActors()
        {
            recoveryTimer += Time.unscaledDeltaTime;
            if (recoveryTimer < 0.5f) return;
            recoveryTimer = 0f;

            foreach (var cc in FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
            {
                var pos = cc.transform.position;
                if (pos.y > -fallRecoveryDepth) continue;

                float y = RealGround.TrySample(pos, top: false, out float ground) ? ground + 0.1f : 1f;
                Place(cc, y);
                Debug.LogWarning($"[MEGATRONUS] {cc.name} fell through the ground - recovered to y={y:F1}.");
            }
        }

        static void Place(CharacterController cc, float y)
        {
            var p = cc.transform.position;
            cc.enabled = false;
            cc.transform.position = new Vector3(p.x, y, p.z);
            cc.enabled = true;
        }
    }
}
