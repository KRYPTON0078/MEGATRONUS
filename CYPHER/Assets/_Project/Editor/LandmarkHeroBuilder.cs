#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Photo-informed accent overlays for Wu Yee Sun Library (E2) and FST blocks (E11/E12):
    /// deep glass curtain belts, sun fins and entry canopies inspired by He Jingtang's UM campus
    /// language. OSM footprints keep collision and the main shell — heroes only add detail.
    /// </summary>
    public static class LandmarkHeroBuilder
    {
        const string MatDir = "Assets/_Project/Art/Materials/Campus";

        [MenuItem("MEGATRONUS/Rebuild Landmark Heroes", priority = 25)]
        public static void RebuildMenu()
        {
            int n = AttachToCampusPrefab();
            MegatronusNotify.Done($"Landmark heroes rebuilt ({n} overlays).");
        }

        public static int AttachToCampusPrefab()
        {
            var campus = AssetDatabase.LoadAssetAtPath<GameObject>(UmOsmCampusBuilder.PrefabPathPublic);
            if (campus == null)
            {
                Debug.LogWarning("[MEGATRONUS] UM_OSM_Campus prefab missing — build OSM campus first.");
                return 0;
            }

            string path = AssetDatabase.GetAssetPath(campus);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old = root.transform.Find("LandmarkHeroes");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var heroes = new GameObject("LandmarkHeroes");
                heroes.transform.SetParent(root.transform, false);

                int n = 0;
                n += BuildLibraryAccents(heroes.transform, root.transform);
                n += BuildAcademicAccents(heroes.transform, root.transform, "E11");
                n += BuildAcademicAccents(heroes.transform, root.transform, "E12");
                n += LibraryEntranceBuilder.AttachToCampusRoot(root.transform);
                n += N6OfficeBuilder.AttachToCampusRoot(root.transform);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                AssetDatabase.SaveAssets();
                return n;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static int BuildLibraryAccents(Transform heroes, Transform campusRoot)
        {
            var bldg = FindBuilding(campusRoot, "E2");
            if (bldg == null) return 0;

            // Ensure OSM shell stays visible (earlier hero pass may have disabled it).
            foreach (var r in bldg.GetComponentsInChildren<Renderer>(true))
                r.enabled = true;

            var bounds = RendererBounds(bldg);
            var go = new GameObject("Hero_Library_E2");
            go.transform.SetParent(heroes, false);
            go.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            var glass = MakeGlass("LibraryGlass", new Color(0.14f, 0.20f, 0.28f, 0.72f), 0.95f);
            var roof = LoadRoof();
            var stone = LoadFacade("Library");

            float w = Mathf.Clamp(bounds.size.x * 0.42f, 12f, 36f);
            float d = Mathf.Clamp(bounds.size.z * 0.28f, 8f, 22f);
            float h = Mathf.Clamp(bounds.size.y, 18f, 32f);
            float faceZ = bounds.extents.z * 0.52f;

            // Thin glass curtain on the east-facing plaza side + light canopy + terrace rail bands.
            Box(go.transform, "GlassBelt", new Vector3(0f, h * 0.42f, faceZ), new Vector3(w, h * 0.38f, 0.22f), glass);
            Box(go.transform, "GlassBeltHigh", new Vector3(0f, h * 0.72f, faceZ), new Vector3(w * 0.7f, h * 0.18f, 0.18f), glass);
            Box(go.transform, "Canopy", new Vector3(0f, h * 0.22f, faceZ + 2.2f), new Vector3(w * 0.55f, 0.28f, 4.5f), roof);
            Box(go.transform, "TerraceBand", new Vector3(0f, h * 0.28f, faceZ + 0.6f), new Vector3(w * 0.9f, 0.35f, 1.2f), stone);
            Box(go.transform, "TerraceBand2", new Vector3(0f, h * 0.48f, faceZ + 0.4f), new Vector3(w * 0.75f, 0.3f, 1.0f), stone);
            return 1;
        }

        static int BuildAcademicAccents(Transform heroes, Transform campusRoot, string code)
        {
            var bldg = FindBuilding(campusRoot, code);
            if (bldg == null) return 0;

            foreach (var r in bldg.GetComponentsInChildren<Renderer>(true))
                r.enabled = true;

            var bounds = RendererBounds(bldg);
            var go = new GameObject("Hero_Academic_" + code);
            go.transform.SetParent(heroes, false);
            go.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            var stone = LoadFacade("Academic");
            var glass = MakeGlass("AcademicGlass_" + code, new Color(0.16f, 0.22f, 0.30f, 0.7f), 0.9f);

            float w = Mathf.Clamp(bounds.size.x * 0.7f, 14f, 40f);
            float d = Mathf.Clamp(bounds.size.z * 0.5f, 10f, 28f);
            float h = Mathf.Clamp(bounds.size.y, 14f, 28f);
            float faceZ = bounds.extents.z * 0.5f;

            Box(go.transform, "GlassFront", new Vector3(0f, h * 0.48f, faceZ), new Vector3(w * 0.9f, h * 0.7f, 0.2f), glass);
            for (int i = -5; i <= 5; i++)
            {
                float x = i * (w * 0.08f);
                Box(go.transform, "Fin" + i, new Vector3(x, h * 0.48f, faceZ + 0.25f), new Vector3(0.14f, h * 0.72f, 0.4f), stone);
            }
            return 1;
        }

        static Transform FindBuilding(Transform campusRoot, string code)
        {
            var buildings = campusRoot.Find("Buildings");
            if (buildings == null) return null;
            foreach (Transform t in buildings)
            {
                if (t.name.StartsWith("B_" + code + "_"))
                    return t;
            }
            return null;
        }

        static Bounds RendererBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, new Vector3(20f, 20f, 20f));
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static void Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        }

        static Material LoadFacade(string style)
        {
            string path = $"{MatDir}/M_Facade_{style}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = new Color(0.9f, 0.86f, 0.78f);
            Directory.CreateDirectory(MatDir);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Material LoadRoof()
        {
            string path = $"{MatDir}/M_Roof.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = new Color(0.75f, 0.74f, 0.7f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Material MakeGlass(string name, Color tint, float smooth)
        {
            string path = $"{MatDir}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", 0.15f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
#endif
