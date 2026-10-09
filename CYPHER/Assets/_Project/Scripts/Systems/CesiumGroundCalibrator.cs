using UnityEngine;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// Aligns streamed Google 3D Tiles terrain with gameplay y=0, then snaps
    /// Krypton (and other CharacterControllers) onto the calibrated ground.
    /// Multi-point samples reduce false hits on rooftops near the origin.
    /// </summary>
    public class CesiumGroundCalibrator : MonoBehaviour
    {
        public int passesToLock = 3;
        public float interval = 0.7f;
        public float sampleRadius = 24f;

        int successfulPasses;
        float timer;
        bool locked;
        CampusWorldSwitch worldSwitch;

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
        }

        [Tooltip("Characters this far below calibrated ground are put back on the nearest real surface.")]
        public float fallRecoveryDepth = 30f;
        float recoveryTimer;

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

            if (!TrySampleGroundY(out float bestY))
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
            {
                locked = true;
                GroundLocked = true;
                SnapActorsToGround();
                if (worldSwitch != null) worldSwitch.OnRealGroundReady();
            }
        }

        bool TrySampleGroundY(out float bestY)
        {
            bestY = float.NegativeInfinity;
            bool found = false;
            // Several samples around the campus origin — prefer the lowest (
            // ground) surface that still belongs to the tileset.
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

            float lowest = float.PositiveInfinity;
            foreach (var o in origins)
            {
                var hits = Physics.RaycastAll(o, Vector3.down, 800f);
                foreach (var hit in hits)
                {
                    if (!IsTileSurface(hit.collider)) continue;
                    if (hit.point.y < lowest)
                    {
                        lowest = hit.point.y;
                        found = true;
                    }
                }
            }

            if (!found) return false;
            bestY = lowest;
            return true;
        }

        void SnapActorsToGround()
        {
            foreach (var cc in FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
            {
                var pos = cc.transform.position;
                var hits = Physics.RaycastAll(new Vector3(pos.x, 400f, pos.z), Vector3.down, 800f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float ground = float.PositiveInfinity;
                foreach (var hit in hits)
                {
                    if (IsTileSurface(hit.collider) && hit.point.y < ground)
                        ground = hit.point.y;
                }
                if (float.IsPositiveInfinity(ground)) continue;

                cc.enabled = false;
                cc.transform.position = new Vector3(pos.x, ground + 0.05f, pos.z);
                cc.enabled = true;
            }

            Debug.Log("[MEGATRONUS] Ground calibrated + actors snapped to real UM terrain.");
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

                float y = 1f;
                var hits = Physics.RaycastAll(new Vector3(pos.x, 400f, pos.z), Vector3.down, 800f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float ground = float.PositiveInfinity;
                foreach (var hit in hits)
                    if (IsTileSurface(hit.collider) && hit.point.y < ground) ground = hit.point.y;
                if (!float.IsPositiveInfinity(ground)) y = ground + 0.1f;
                cc.enabled = false;
                cc.transform.position = new Vector3(pos.x, y, pos.z);
                cc.enabled = true;
                Debug.LogWarning($"[MEGATRONUS] {cc.name} fell through the tiles - recovered to y={y:F1}.");
            }
        }
    }
}
