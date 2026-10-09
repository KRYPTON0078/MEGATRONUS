using System;
using System.Collections.Generic;
using System.IO;
using Cypher.Systems;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Builds the walkable UM campus from OpenStreetMap (Data/UM_Campus.json, produced by
    /// tools/osm_to_unity.py): every building footprint extruded with UM-style facades,
    /// the campus ground, lawns, water, pitches and the full road / footway network.
    /// Output: Prefabs/UM_OSM_Campus.prefab (+ Generated/UM_OSM_Meshes.asset).
    /// </summary>
    public static class UmOsmCampusBuilder
    {
        const string JsonPath = "Assets/_Project/Data/UM_Campus.json";
        const string PrefabPath = "Assets/_Project/Prefabs/UM_OSM_Campus.prefab";
        const string MeshAssetPath = "Assets/_Project/Generated/UM_OSM_Meshes.asset";
        const string MatDir = "Assets/_Project/Art/Materials/Campus";

        const float SkirtDepth = 3f;     // walls continue below y=0 so uneven tiles never show a gap
        const float Parapet = 0.9f;
        const float BayWidth = 4f;       // one facade texture tile = 4 bays x 4 floors

        #region JSON model
        [Serializable] class Ring { public float[] p; }
        [Serializable] class Building
        {
            public long id; public string refCode; public string name; public string kind;
            public float height; public int levels; public Ring outer; public Ring[] holes;
        }
        [Serializable] class Area { public long id; public string kind; public Ring outer; public Ring[] holes; }
        [Serializable] class Road { public long id; public string kind; public string name; public float width; public bool bridge; public float[] p; }
        [Serializable] class CampusData
        {
            public double originLat; public double originLon;
            public Ring[] boundary; public Building[] buildings; public Area[] areas; public Road[] roads;
        }
        #endregion

        [MenuItem("MEGATRONUS/Build UM OSM Campus")]
        public static void BuildMenu()
        {
            var prefab = BuildPrefab();
            if (prefab != null) Selection.activeObject = prefab;
        }

        /// <summary>Instantiates the campus prefab (building it if needed) into the open scene.</summary>
        public static GameObject PlaceInScene(bool night)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? BuildPrefab();
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.GetComponent<UmOsmCampus>().night = night;
            return go;
        }

        public static List<Vector2> LoadBoundary()
        {
            var data = Load();
            var list = new List<Vector2>();
            if (data?.boundary == null || data.boundary.Length == 0) return list;
            Ring biggest = null;
            float best = 0f;
            foreach (var r in data.boundary)
            {
                float a = Mathf.Abs(PolygonTriangulator.Area(ToPts(r)));
                if (a > best) { best = a; biggest = r; }
            }
            return biggest != null ? ToPts(biggest) : list;
        }

        static CampusData Load()
        {
            var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            if (ta == null)
            {
                Debug.LogError($"[MEGATRONUS] {JsonPath} missing - run tools/osm_to_unity.py first.");
                return null;
            }
            return JsonUtility.FromJson<CampusData>(ta.text);
        }

        public static GameObject BuildPrefab()
        {
            var data = Load();
            if (data == null) return null;

            var mats = new CampusMaterials();
            var boundary = LoadBoundary();
            var meshes = new List<Mesh>();

            var root = new GameObject("UM_OSM_Campus");
            root.AddComponent<UmOsmCampus>();
            var buildingsRoot = Child(root, "Buildings");
            var groundRoot = Child(root, "Ground");

            int built = 0;
            foreach (var b in data.buildings)
            {
                var mesh = BuildingMesh(b, out var centre);
                if (mesh == null) continue;
                meshes.Add(mesh);
                var go = Child(buildingsRoot, BuildingName(b));
                go.transform.localPosition = new Vector3(centre.x, 0f, centre.y);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { mats.Facade(b.kind, b.id), mats.Roof };
                mr.shadowCastingMode = ShadowCastingMode.On;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                go.AddComponent<UmOsmSurface>().isGround = false;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                built++;
            }

            // Ground layers: campus base, then areas, then roads; small lifts keep them z-fight free.
            var layers = new Dictionary<string, SurfaceBatch>();
            SurfaceBatch Batch(string key, Material m, float tile, bool collide)
            {
                if (!layers.TryGetValue(key, out var sb))
                    layers[key] = sb = new SurfaceBatch { name = key, material = m, tile = tile, collide = collide };
                return sb;
            }

            if (boundary.Count >= 3)
                Batch("Ground_Campus", mats.Grass, 5f, true).AddPolygon(boundary, null, 0f);

            foreach (var a in data.areas)
            {
                var outer = ToPts(a.outer);
                if (boundary.Count >= 3 && !PolygonTriangulator.Contains(boundary, Centroid(outer))) continue;
                var holes = new List<List<Vector2>>();
                if (a.holes != null) foreach (var h in a.holes) holes.Add(ToPts(h));
                switch (a.kind)
                {
                    case "water": Batch("Area_Water", mats.Water, 12f, false).AddPolygon(outer, holes, 0.012f); break;
                    case "pitch": case "track": Batch("Area_Pitch", mats.Turf, 3f, false).AddPolygon(outer, holes, 0.03f); break;
                    case "parking": Batch("Area_Parking", mats.Asphalt, 6f, false).AddPolygon(outer, holes, 0.03f); break;
                    case "wood": case "flowerbed": Batch("Area_Soil", mats.Soil, 4f, false).AddPolygon(outer, holes, 0.025f); break;
                    default: Batch("Area_Lawn", mats.Grass, 4f, false).AddPolygon(outer, holes, 0.02f); break;
                }
            }

            foreach (var r in data.roads)
            {
                var pts = new List<Vector2>();
                for (int i = 0; i + 1 < r.p.Length; i += 2) pts.Add(new Vector2(r.p[i], r.p[i + 1]));
                if (boundary.Count >= 3) pts = ClipToBoundary(pts, boundary);
                if (pts.Count < 2) continue;
                switch (r.kind)
                {
                    case "footway": case "path": case "steps": case "cycleway":
                        if (r.name == "Central Avenue")
                            Batch("Road_CentralAvenue", mats.Plaza, 3f, true).AddRibbon(pts, r.width, 0.075f);
                        else
                            Batch("Road_Footway", mats.Paving, 2.5f, true).AddRibbon(pts, r.width, 0.065f);
                        break;
                    case "pedestrian":
                        Batch("Road_Pedestrian", mats.Plaza, 3f, true).AddRibbon(pts, r.width, 0.07f);
                        break;
                    default:
                        Batch("Road_Asphalt", mats.Asphalt, 6f, true).AddRibbon(pts, r.width, 0.05f);
                        break;
                }
            }

            foreach (var sb in layers.Values)
            {
                var mesh = sb.ToMesh();
                if (mesh == null) continue;
                meshes.Add(mesh);
                var go = Child(groundRoot, sb.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = sb.material;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (sb.collide)
                {
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    go.AddComponent<UmOsmSurface>().isGround = true;
                }
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            }

            // Invisible floor beyond the campus so nobody falls off the edge of the world.
            var floor = Child(root, "WorldFloor");
            var box = floor.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.55f, 0f);
            box.size = new Vector3(12000f, 1f, 12000f);
            floor.AddComponent<UmOsmSurface>().isGround = true;

            SaveMeshes(meshes);
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            Debug.Log($"[MEGATRONUS] UM OSM campus built: {built} buildings, {data.areas.Length} areas, " +
                      $"{data.roads.Length} ways -> {PrefabPath}");
            return prefab;
        }

        #region Buildings
        static string BuildingName(Building b)
        {
            string label = string.IsNullOrEmpty(b.name) ? b.kind : b.name;
            if (label.Length > 48) label = label.Substring(0, 48);
            return string.IsNullOrEmpty(b.refCode) ? $"B_{label}_{b.id}" : $"B_{b.refCode}_{label}";
        }

        static float FloorHeight(Building b)
        {
            if (b.levels > 0) return Mathf.Clamp((b.height - 1.2f) / b.levels, 2.8f, 5f);
            switch (b.kind)
            {
                case "residential": return 3.1f;
                case "library": return 4.2f;
                case "commercial": return 3.6f;
                default: return 3.8f;
            }
        }

        static Mesh BuildingMesh(Building b, out Vector2 centre)
        {
            centre = Vector2.zero;
            var outer = ToPts(b.outer);
            if (outer.Count < 3) return null;
            var holes = new List<List<Vector2>>();
            if (b.holes != null) foreach (var h in b.holes) holes.Add(ToPts(h));
            // Walls face the right-hand side of each edge: outer rings CCW, courtyards CW.
            if (PolygonTriangulator.Area(outer) < 0f) outer.Reverse();
            foreach (var h in holes) if (PolygonTriangulator.Area(h) > 0f) h.Reverse();

            var c = Centroid(outer);
            centre = c;
            for (int i = 0; i < outer.Count; i++) outer[i] -= c;
            foreach (var h in holes) for (int i = 0; i < h.Count; i++) h[i] -= c;

            float top = Mathf.Max(3f, b.height);
            float floorH = FloorHeight(b);

            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var walls = new List<int>();
            var roof = new List<int>();

            AddWalls(outer, top, floorH, v, uv, walls, roof);
            foreach (var h in holes) AddWalls(h, top, floorH, v, uv, walls, roof);

            var tri = new List<int>();
            var ring = PolygonTriangulator.Triangulate(outer, holes, tri);
            int baseIdx = v.Count;
            foreach (var p in ring)
            {
                v.Add(new Vector3(p.x, top, p.y));
                uv.Add(new Vector2(p.x + c.x, p.y + c.y) / 6f);
            }
            int roofStart = roof.Count;
            for (int i = 0; i < tri.Count; i += 3)
            {
                // CCW in (x, z) faces down in Unity; swap to face the sky.
                roof.Add(baseIdx + tri[i]); roof.Add(baseIdx + tri[i + 2]); roof.Add(baseIdx + tri[i + 1]);
            }
            int before = v.Count;
            SubdivideFlat(v, roof, roofStart, MaxFlatEdge);
            for (int i = before; i < v.Count; i++) uv.Add(new Vector2(v[i].x + c.x, v[i].z + c.y) / 6f);

            var mesh = new Mesh { name = "Bldg_" + (string.IsNullOrEmpty(b.refCode) ? b.id.ToString() : b.refCode + "_" + b.id) };
            mesh.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(walls, 0);
            mesh.SetTriangles(roof, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddWalls(List<Vector2> ring, float top, float floorH,
            List<Vector3> v, List<Vector2> uv, List<int> walls, List<int> roof)
        {
            float tileW = BayWidth * 4f, tileH = floorH * 4f;
            for (int i = 0; i < ring.Count; i++)
            {
                var a = ring[i];
                var b = ring[(i + 1) % ring.Count];
                float len = Vector2.Distance(a, b);
                if (len < 0.05f) continue;

                float bays = len / BayWidth;
                float pad = (Mathf.Ceil(bays) - bays) * 0.5f * BayWidth; // centre windows on the edge
                float u0 = pad / tileW, u1 = (pad + len) / tileW;

                // Facade, including the parapet band above the roof.
                Quad(v, uv, walls, a, b, -SkirtDepth, top + Parapet, u0, u1, -SkirtDepth / tileH, (top + Parapet) / tileH);
                // Inner parapet face (concrete), seen from the roof.
                Quad(v, uv, roof, b, a, top, top + Parapet, 0f, len / 6f, 0f, Parapet / 6f);
            }
        }

        /// <summary>Wall quad facing the right-hand side of a -> b (outside for CCW rings).</summary>
        static void Quad(List<Vector3> v, List<Vector2> uv, List<int> tris, Vector2 a, Vector2 b,
            float y0, float y1, float u0, float u1, float v0, float v1)
        {
            int i = v.Count;
            v.Add(new Vector3(a.x, y0, a.y)); uv.Add(new Vector2(u0, v0));
            v.Add(new Vector3(a.x, y1, a.y)); uv.Add(new Vector2(u0, v1));
            v.Add(new Vector3(b.x, y1, b.y)); uv.Add(new Vector2(u1, v1));
            v.Add(new Vector3(b.x, y0, b.y)); uv.Add(new Vector2(u1, v0));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }
        #endregion

        #region Ground
        class SurfaceBatch
        {
            public string name;
            public Material material;
            public float tile;
            public bool collide;
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<int> t = new List<int>();

            public void AddPolygon(List<Vector2> outer, List<List<Vector2>> holes, float y)
            {
                var tri = new List<int>();
                var ring = PolygonTriangulator.Triangulate(outer, holes, tri);
                int b = v.Count, start = t.Count;
                foreach (var p in ring) v.Add(new Vector3(p.x, y, p.y));
                for (int i = 0; i < tri.Count; i += 3)
                {
                    t.Add(b + tri[i]); t.Add(b + tri[i + 2]); t.Add(b + tri[i + 1]);
                }
                SubdivideFlat(v, t, start, MaxFlatEdge);
            }

            public void AddRibbon(List<Vector2> pts, float width, float y)
            {
                float hw = width * 0.5f;
                int b = v.Count;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 dPrev = i > 0 ? (pts[i] - pts[i - 1]).normalized : Vector2.zero;
                    Vector2 dNext = i < pts.Count - 1 ? (pts[i + 1] - pts[i]).normalized : Vector2.zero;
                    Vector2 nPrev = new Vector2(-dPrev.y, dPrev.x), nNext = new Vector2(-dNext.y, dNext.x);
                    Vector2 n;
                    float scale = 1f;
                    if (i == 0) n = nNext;
                    else if (i == pts.Count - 1) n = nPrev;
                    else
                    {
                        n = (nPrev + nNext).normalized;
                        if (n.sqrMagnitude < 1e-6f) n = nNext;
                        scale = Mathf.Min(1f / Mathf.Max(0.25f, Vector2.Dot(n, nNext)), 2f);
                    }
                    var l = pts[i] + n * hw * scale;
                    var r = pts[i] - n * hw * scale;
                    v.Add(new Vector3(l.x, y, l.y));
                    v.Add(new Vector3(r.x, y, r.y));
                }
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    int l0 = b + i * 2, r0 = l0 + 1, l1 = l0 + 2, r1 = l0 + 3;
                    AddUp(l0, r0, l1);
                    AddUp(r0, r1, l1);
                }
                // Round-ish joints: a small disc at every vertex hides gaps where ways meet.
                foreach (var p in pts) AddDisc(p, hw, y);
            }

            void AddDisc(Vector2 c, float r, float y)
            {
                const int seg = 10;
                int b = v.Count;
                v.Add(new Vector3(c.x, y, c.y));
                for (int i = 0; i < seg; i++)
                {
                    float ang = i * Mathf.PI * 2f / seg;
                    v.Add(new Vector3(c.x + Mathf.Cos(ang) * r, y, c.y + Mathf.Sin(ang) * r));
                }
                for (int i = 0; i < seg; i++)
                    AddUp(b, b + 1 + i, b + 1 + (i + 1) % seg);
            }

            void AddUp(int a, int b, int c)
            {
                var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (n.y >= 0f) { t.Add(a); t.Add(b); t.Add(c); }
                else { t.Add(a); t.Add(c); t.Add(b); }
            }

            public Mesh ToMesh()
            {
                if (t.Count == 0) return null;
                var uv = new List<Vector2>(v.Count);
                foreach (var p in v) uv.Add(new Vector2(p.x / tile, p.z / tile)); // world-planar: overlaps stay seamless
                var normals = new List<Vector3>(v.Count);
                for (int i = 0; i < v.Count; i++) normals.Add(Vector3.up);
                var tangents = new List<Vector4>(v.Count);
                for (int i = 0; i < v.Count; i++) tangents.Add(new Vector4(1f, 0f, 0f, 1f));

                var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v);
                m.SetUVs(0, uv);
                m.SetNormals(normals);
                m.SetTangents(tangents);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        // PhysX degrades on triangles longer than ~500 m; flat surfaces split freely (no visible T-junction cracks).
        const float MaxFlatEdge = 40f;

        static void SubdivideFlat(List<Vector3> v, List<int> t, int start, float maxEdge)
        {
            var queue = new List<int>(t.GetRange(start, t.Count - start));
            t.RemoveRange(start, t.Count - start);
            float max2 = maxEdge * maxEdge;
            for (int q = 0; q < queue.Count; q += 3)
            {
                int a = queue[q], b = queue[q + 1], c = queue[q + 2];
                float ab = (v[a] - v[b]).sqrMagnitude, bc = (v[b] - v[c]).sqrMagnitude, ca = (v[c] - v[a]).sqrMagnitude;
                if (ab <= max2 && bc <= max2 && ca <= max2 || queue.Count > 2_000_000)
                {
                    t.Add(a); t.Add(b); t.Add(c);
                    continue;
                }
                // Split the longest edge; winding is preserved in both halves.
                if (ab >= bc && ab >= ca) { int m = Mid(v, a, b); queue.AddRange(new[] { a, m, c, m, b, c }); }
                else if (bc >= ca) { int m = Mid(v, b, c); queue.AddRange(new[] { a, b, m, a, m, c }); }
                else { int m = Mid(v, c, a); queue.AddRange(new[] { a, b, m, m, b, c }); }
            }
        }

        static int Mid(List<Vector3> v, int a, int b)
        {
            v.Add((v[a] + v[b]) * 0.5f);
            return v.Count - 1;
        }

        static List<Vector2> ClipToBoundary(List<Vector2> pts, List<Vector2> boundary)
        {
            // Keep the run of points inside the campus (ways crossing the edge are trimmed).
            var kept = new List<Vector2>();
            foreach (var p in pts)
                if (PolygonTriangulator.Contains(boundary, p)) kept.Add(p);
            return kept;
        }
        #endregion

        #region Helpers
        static GameObject Child(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static List<Vector2> ToPts(Ring r)
        {
            var list = new List<Vector2>();
            if (r?.p == null) return list;
            for (int i = 0; i + 1 < r.p.Length; i += 2) list.Add(new Vector2(r.p[i], r.p[i + 1]));
            return list;
        }

        static Vector2 Centroid(List<Vector2> pts)
        {
            var s = Vector2.zero;
            foreach (var p in pts) s += p;
            return pts.Count > 0 ? s / pts.Count : s;
        }

        static void SaveMeshes(List<Mesh> meshes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MeshAssetPath));
            AssetDatabase.DeleteAsset(MeshAssetPath);
            if (meshes.Count == 0) return;
            AssetDatabase.CreateAsset(meshes[0], MeshAssetPath);
            for (int i = 1; i < meshes.Count; i++)
                AssetDatabase.AddObjectToAsset(meshes[i], MeshAssetPath);
            AssetDatabase.SaveAssets();
        }
        #endregion

        #region Materials
        /// <summary>URP Lit materials from the CC0 ambientCG scans + generated UM facades.</summary>
        class CampusMaterials
        {
            readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

            public Material Grass => Get("Grass004", null, 0.9f, Color.white);
            public Material Turf => Get("Grass004", "Turf", 0.9f, new Color(0.8f, 1f, 0.75f));
            public Material Soil => Get("Ground037", null, 0.9f, Color.white);
            public Material Paving => Get("Tiles038", null, 1f, Color.white);
            public Material Plaza => Get("PavingStones136", null, 1f, Color.white);
            public Material Asphalt => Get("Asphalt031", null, 1f, new Color(0.82f, 0.82f, 0.84f));
            public Material Roof => Get("Concrete034", "Roof", 1f, new Color(0.85f, 0.84f, 0.8f));
            public Material Water => GetWater();

            public Material Facade(string kind, long id)
            {
                bool alt = (id * 2654435761L & 0xFFFF) % 3 == 0; // stable per building, ~1 in 3
                string style = kind == "library" ? "Library"
                    : kind == "residential" ? (alt ? "ResidentialB" : "Residential")
                    : kind == "commercial" ? "Commercial"
                    : kind == "academic" ? (alt ? "AcademicB" : "Academic")
                    : "Service";
                return Get("Facade_" + style, null, 1f, Color.white);
            }

            Material Get(string set, string variant, float smoothScale, Color tint)
            {
                string key = variant ?? set;
                if (cache.TryGetValue(key, out var cached)) return cached;

                string matPath = $"{MatDir}/M_{key}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, matPath);
                }

                string dir = $"{MatDir}/{set}";
                var color = Tex(dir, "_Color", srgb: true, normal: false);
                var normalMap = Tex(dir, "_NormalGL", srgb: false, normal: true);
                var ms = Tex(dir, "_MetalSmooth", srgb: false, normal: false);
                var ao = Tex(dir, "_AmbientOcclusion", srgb: false, normal: false);
                var em = Tex(dir, "_Emission", srgb: true, normal: false);

                mat.SetTexture("_BaseMap", color);
                mat.SetColor("_BaseColor", tint);
                if (normalMap != null)
                {
                    mat.SetTexture("_BumpMap", normalMap);
                    mat.SetFloat("_BumpScale", 1f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (ms != null)
                {
                    mat.SetTexture("_MetallicGlossMap", ms);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetFloat("_Smoothness", smoothScale);
                }
                mat.SetFloat("_Metallic", 0f);
                if (ao != null)
                {
                    mat.SetTexture("_OcclusionMap", ao);
                    mat.SetFloat("_OcclusionStrength", 1f);
                    mat.EnableKeyword("_OCCLUSIONMAP");
                }
                if (em != null)
                {
                    // Night windows: UmOsmCampus raises _EmissionColor at runtime.
                    mat.SetTexture("_EmissionMap", em);
                    mat.SetColor("_EmissionColor", Color.black);
                    mat.DisableKeyword("_EMISSION");
                }
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                cache[key] = mat;
                return mat;
            }

            Material GetWater()
            {
                const string key = "Water";
                if (cache.TryGetValue(key, out var cached)) return cached;
                string matPath = $"{MatDir}/M_Water.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.SetColor("_BaseColor", new Color(0.09f, 0.2f, 0.22f));
                mat.SetFloat("_Smoothness", 0.96f);
                mat.SetFloat("_Metallic", 0.05f);
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{MatDir}/Concrete034/Concrete034_2K-JPG_NormalGL.jpg");
                if (n != null)
                {
                    mat.SetTexture("_BumpMap", n);
                    mat.SetFloat("_BumpScale", 0.25f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(mat);
                cache[key] = mat;
                return mat;
            }

            static Texture2D Tex(string dir, string suffix, bool srgb, bool normal)
            {
                if (!AssetDatabase.IsValidFolder(dir)) return null;
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string file = Path.GetFileNameWithoutExtension(path);
                    if (!file.EndsWith(suffix, StringComparison.Ordinal)) continue;

                    var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                    bool dirty = false;
                    if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; dirty = true; }
                    if (!normal && imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; dirty = true; }
                    if (suffix == "_MetalSmooth" && imp.alphaSource != TextureImporterAlphaSource.FromInput) { imp.alphaSource = TextureImporterAlphaSource.FromInput; dirty = true; }
                    if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; dirty = true; }
                    if (imp.anisoLevel != 8) { imp.anisoLevel = 8; dirty = true; }
                    if (imp.mipmapEnabled == false) { imp.mipmapEnabled = true; dirty = true; }
                    if (dirty) imp.SaveAndReimport();
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
                return null;
            }
        }
        #endregion
    }
}
