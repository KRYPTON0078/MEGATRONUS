using System.Collections.Generic;
using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Root of the OpenStreetMap-built UM campus (buildings, walkways, lawns, water).
    /// Google 3D Tiles have no building geometry over Hengqin, so this is the walkable
    /// campus; the tiles are clipped inside the campus boundary and only frame it.
    /// </summary>
    public class UmOsmCampus : MonoBehaviour
    {
        public static UmOsmCampus Instance { get; private set; }

        [Tooltip("Lights the facade windows (emission maps) for night scenes.")]
        public bool night;
        public Color windowGlow = new Color(1f, 0.82f, 0.6f);
        public float windowIntensity = 2.2f;

        void Awake()
        {
            Instance = this;
            if (night) LightWindows();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void LightWindows()
        {
            var lit = new Dictionary<Material, Material>();
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty("_EmissionMap") || m.GetTexture("_EmissionMap") == null) continue;
                    if (!lit.TryGetValue(m, out var n))
                    {
                        n = new Material(m) { name = m.name + "_Night" };
                        n.EnableKeyword("_EMISSION");
                        n.SetColor("_EmissionColor", windowGlow * windowIntensity);
                        n.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                        lit[m] = n;
                    }
                    mats[i] = n;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }

    /// <summary>Finds the real walking surface: OSM campus ground first, Cesium tiles as fallback.</summary>
    public static class RealGround
    {
        static readonly RaycastHit[] Hits = new RaycastHit[64];

        public static bool TrySample(Vector3 at, bool top, out float y)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(at.x, 800f, at.z), Vector3.down, Hits, 1600f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            float osm = float.NegativeInfinity, tiles = top ? float.NegativeInfinity : float.PositiveInfinity;
            bool haveOsm = false, haveTiles = false;
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider;
                var surf = c.GetComponent<UmOsmSurface>();
                if (surf != null)
                {
                    if (!top && !surf.isGround) continue;
                    if (Hits[i].point.y > osm) { osm = Hits[i].point.y; haveOsm = true; }
                }
                else if (CesiumGroundCalibrator.IsTileSurface(c))
                {
                    float hy = Hits[i].point.y;
                    if (top ? hy > tiles : hy < tiles) { tiles = hy; haveTiles = true; }
                }
            }

            y = haveOsm ? osm : tiles;
            return haveOsm || haveTiles;
        }
    }
}
