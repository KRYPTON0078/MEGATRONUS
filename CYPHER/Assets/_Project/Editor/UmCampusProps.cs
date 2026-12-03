using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cypher.Systems;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cypher.EditorTools
{
    /// <summary>
    /// CC0 Poly Haven trees, shrubs and street furniture (built by tools/build_props.py) turned into
    /// campus-ready prefabs: URP Lit materials from materials.json, LOD thresholds, real-world sizes, colliders.
    /// </summary>
    public static class UmCampusProps
    {
        const string PropsDir = "Assets/_Project/Art/Props";

        public enum Kind { Tree, Shrub, Lamp, Bench, Bin, Planter }

        class Spec
        {
            public Kind kind; public float height; public float[] lods;
            public Spec(Kind k, float h, params float[] l) { kind = k; height = h; lods = l; }
        }

        static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>
        {
            // Slightly higher LOD screen heights keep HD canopies longer under Ultra.
            { "jacaranda_tree", new Spec(Kind.Tree, 11f, 0.42f, 0.18f, 0.06f, 0.012f) },
            { "island_tree_01", new Spec(Kind.Tree, 10f, 0.42f, 0.18f, 0.06f, 0.012f) },
            { "island_tree_02", new Spec(Kind.Tree, 8.5f, 0.42f, 0.18f, 0.06f, 0.012f) },
            { "shrub_02", new Spec(Kind.Shrub, 1.4f, 0.02f) },
            { "shrub_03", new Spec(Kind.Shrub, 1.1f, 0.02f) },
            { "shrub_04", new Spec(Kind.Shrub, 1.6f, 0.02f) },
            { "painted_wooden_bench", new Spec(Kind.Bench, 0f, 0.02f) },
            { "metal_trash_can", new Spec(Kind.Bin, 0f, 0.02f) },
            { "planter_box_02", new Spec(Kind.Planter, 0f, 0.02f) },
        };

        [Serializable] class MatEntry { public string name; public bool alphaClip; public bool transparent; }
        [Serializable] class MatList { public MatEntry[] items; }

        public const string LampPost = "um_lamp_post";

        public static string[] Of(Kind k) => k == Kind.Lamp
            ? new[] { LampPost }
            : Specs.Where(s => s.Value.kind == k).Select(s => s.Key).ToArray();

        /// <summary>Asset id -> campus prefab (only assets present on disk).</summary>
        public static Dictionary<string, GameObject> EnsurePrefabs()
        {
            var result = new Dictionary<string, GameObject>();
            foreach (var kv in Specs)
            {
                string dir = $"{PropsDir}/{kv.Key}";
                string fbx = $"{dir}/{kv.Key}.fbx";
                if (!File.Exists(fbx)) continue;
                var mats = BuildMaterials(dir);
                ConfigureModel(fbx, mats);
                var prefab = BuildPrefab(kv.Key, kv.Value, fbx, $"{dir}/{kv.Key}_Campus.prefab");
                if (prefab != null) result[kv.Key] = prefab;
            }
            result[LampPost] = BuildLampPost();
            AssetDatabase.SaveAssets();
            return result;
        }

        /// <summary>Slim modern LED pole like the ones along UM's avenues; the head faces local +Z.</summary>
        static GameObject BuildLampPost()
        {
            string dir = $"{PropsDir}/UM_LampPost";
            Directory.CreateDirectory(dir);
            string whitePath = $"{dir}/LampLens_Emission.png";
            if (!File.Exists(whitePath))
            {
                var t = new Texture2D(4, 4);
                var px = new Color[16];
                for (int i = 0; i < px.Length; i++) px[i] = Color.white;
                t.SetPixels(px);
                File.WriteAllBytes(whitePath, t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(whitePath);
            }
            var white = AssetDatabase.LoadAssetAtPath<Texture2D>(whitePath);

            Material Mat(string name, Color c, float metal, float smooth, bool lens)
            {
                string p = $"{dir}/M_{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", smooth);
                if (lens)
                {
                    m.SetTexture("_EmissionMap", white);
                    m.SetColor("_EmissionColor", Color.black);
                }
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
                return m;
            }
            var metalMat = Mat("LampMetal", new Color(0.23f, 0.24f, 0.25f), 0.7f, 0.45f, false);
            var lensMat = Mat("LampLens", new Color(0.95f, 0.95f, 0.92f), 0f, 0.8f, true);

            var root = new GameObject(LampPost);
            var renderers = new List<Renderer>();
            void Part(PrimitiveType type, Vector3 pos, Vector3 scale, Material m)
            {
                var go = GameObject.CreatePrimitive(type);
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = m;
                renderers.Add(r);
            }
            Part(PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0f), new Vector3(0.34f, 0.15f, 0.34f), metalMat);
            Part(PrimitiveType.Cylinder, new Vector3(0f, 2.35f, 0f), new Vector3(0.13f, 2.3f, 0.13f), metalMat);
            Part(PrimitiveType.Cube, new Vector3(0f, 4.58f, 0.42f), new Vector3(0.07f, 0.06f, 0.9f), metalMat);
            Part(PrimitiveType.Cube, new Vector3(0f, 4.55f, 0.95f), new Vector3(0.3f, 0.09f, 0.62f), metalMat);
            Part(PrimitiveType.Cube, new Vector3(0f, 4.5f, 0.95f), new Vector3(0.24f, 0.012f, 0.52f), lensMat);

            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.01f, renderers.ToArray()) });
            group.RecalculateBounds();
            var c = root.AddComponent<CapsuleCollider>();
            c.radius = 0.12f; c.height = 4.6f; c.center = new Vector3(0f, 2.3f, 0f);
            var lamp = root.AddComponent<UmStreetLamp>();
            lamp.lightOffset = new Vector3(0f, 4.4f, 0.95f);
            GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.OccludeeStatic);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{dir}/UM_LampPost.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static Dictionary<string, Material> BuildMaterials(string dir)
        {
            var map = new Dictionary<string, Material>();
            string json = File.ReadAllText($"{dir}/materials.json");
            var list = JsonUtility.FromJson<MatList>("{\"items\":" + json + "}");
            foreach (var e in list.items)
            {
                if (map.ContainsKey(e.name)) continue;
                string path = $"{dir}/M_{e.name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                var baseMap = Tex($"{dir}/Textures/{e.name}_BaseMap.png", TexUse.Color, e.alphaClip);
                var normal = Tex($"{dir}/Textures/{e.name}_Normal.png", TexUse.Normal, false);
                var ms = Tex($"{dir}/Textures/{e.name}_MetalSmooth.png", TexUse.Data, false);

                mat.SetTexture("_BaseMap", baseMap);
                mat.SetColor("_BaseColor", Color.white);
                if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
                if (ms != null)
                {
                    mat.SetTexture("_MetallicGlossMap", ms);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetFloat("_Smoothness", 1f);
                    // AO lives in G of the same texture, which is the channel URP samples for occlusion.
                    mat.SetTexture("_OcclusionMap", ms);
                    mat.SetFloat("_OcclusionStrength", 1f);
                    mat.EnableKeyword("_OCCLUSIONMAP");
                }

                if (e.alphaClip)
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.5f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetFloat("_Cull", (float)CullMode.Off);
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                }
                else if (e.transparent)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    mat.SetFloat("_ZWrite", 0f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                    mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.35f));
                }
                if (e.name.Contains("bulb") || e.name.Contains("glass"))
                {
                    // UmOsmCampus lights every material with an emission map at night.
                    mat.SetTexture("_EmissionMap", baseMap);
                    mat.SetColor("_EmissionColor", Color.black);
                }
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                map[e.name] = mat;
            }
            return map;
        }

        enum TexUse { Color, Normal, Data }

        static Texture2D Tex(string path, TexUse use, bool alphaClip)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            bool dirty = false;
            void Set<T>(T cur, T want, Action apply) { if (!EqualityComparer<T>.Default.Equals(cur, want)) { apply(); dirty = true; } }
            Set(imp.textureType, use == TexUse.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default,
                () => imp.textureType = use == TexUse.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default);
            Set(imp.sRGBTexture, use == TexUse.Color, () => imp.sRGBTexture = use == TexUse.Color);
            Set(imp.alphaSource, use == TexUse.Normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput,
                () => imp.alphaSource = use == TexUse.Normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput);
            Set(imp.alphaIsTransparency, alphaClip, () => imp.alphaIsTransparency = alphaClip);
            // Keeps alpha-tested foliage from thinning out in the mip chain at distance.
            Set(imp.mipMapsPreserveCoverage, alphaClip, () => imp.mipMapsPreserveCoverage = alphaClip);
            if (alphaClip) Set(imp.alphaTestReferenceValue, 0.5f, () => imp.alphaTestReferenceValue = 0.5f);
            Set(imp.anisoLevel, 8, () => imp.anisoLevel = 8);
            Set(imp.maxTextureSize, 1024, () => imp.maxTextureSize = 1024);
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ConfigureModel(string fbx, Dictionary<string, Material> mats)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            bool dirty = false;
            if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            { imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; dirty = true; }
            if (imp.animationType != ModelImporterAnimationType.None) { imp.animationType = ModelImporterAnimationType.None; dirty = true; }
            if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }
            if (imp.importCameras || imp.importLights) { imp.importCameras = false; imp.importLights = false; dirty = true; }
            if (imp.importTangents != ModelImporterTangents.CalculateMikk) { imp.importTangents = ModelImporterTangents.CalculateMikk; dirty = true; }
            if (dirty) imp.SaveAndReimport();

            var existing = imp.GetExternalObjectMap();
            bool remapped = false;
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>())
            {
                string key = mats.Keys.OrderByDescending(k => k.Length).FirstOrDefault(k => m.name.StartsWith(k, StringComparison.Ordinal));
                if (key == null) continue;
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name);
                if (existing.TryGetValue(id, out var cur) && cur == mats[key]) continue;
                imp.AddRemap(id, mats[key]);
                remapped = true;
            }
            if (remapped) imp.SaveAndReimport();
        }

        static GameObject BuildPrefab(string id, Spec spec, string fbx, string path)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) return null;
            var root = new GameObject(id);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(root.transform, false);
            inst.name = "Model";

            var renderers = inst.GetComponentsInChildren<MeshRenderer>();
            var b = Bounds(renderers);
            if (spec.height > 0f && b.size.y > 0.01f)
            {
                float s = spec.height / b.size.y;
                inst.transform.localScale = Vector3.one * s;
                b = Bounds(renderers);
            }
            // Pivot at the base, centred on the trunk / footprint.
            inst.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            b = Bounds(renderers);

            foreach (var lg in inst.GetComponentsInChildren<LODGroup>()) UnityEngine.Object.DestroyImmediate(lg);
            var group = root.AddComponent<LODGroup>();
            if (spec.kind == Kind.Tree)
            {
                var lods = new List<LOD>();
                for (int i = 0; i < spec.lods.Length; i++)
                {
                    var rs = renderers.Where(r => r.name.EndsWith("_LOD" + i, StringComparison.Ordinal)).Cast<Renderer>().ToArray();
                    if (rs.Length > 0) lods.Add(new LOD(spec.lods[i], rs));
                }
                group.SetLODs(lods.ToArray());
            }
            else
            {
                group.SetLODs(new[] { new LOD(spec.lods[0], renderers.Cast<Renderer>().ToArray()) });
            }
            group.RecalculateBounds();

            foreach (var r in renderers)
            {
                r.shadowCastingMode = spec.kind == Kind.Shrub ? ShadowCastingMode.Off : ShadowCastingMode.On;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
            }

            switch (spec.kind)
            {
                case Kind.Tree:
                {
                    var c = root.AddComponent<CapsuleCollider>();
                    c.radius = 0.35f; c.height = 6f; c.center = new Vector3(0f, 3f, 0f);
                    break;
                }
                case Kind.Bench: case Kind.Bin: case Kind.Planter:
                {
                    var c = root.AddComponent<BoxCollider>();
                    c.center = b.center; c.size = b.size;
                    break;
                }
            }
            GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.OccludeeStatic);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static Bounds Bounds(MeshRenderer[] rs)
        {
            var b = new Bounds();
            bool first = true;
            foreach (var r in rs)
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }
}
