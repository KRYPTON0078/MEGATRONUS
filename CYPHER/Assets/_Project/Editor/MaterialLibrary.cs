#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Builds and caches URP materials from the downloaded CC0 assets
    /// (Polyhaven HDRIs + ambientCG PBR sets under Assets/_Project/Art).
    /// Converts ambientCG roughness maps into URP metallic-smoothness maps.
    /// </summary>
    public static class MaterialLibrary
    {
        const string ArtRoot = "Assets/_Project/Art";
        const string TexRoot = ArtRoot + "/Textures";
        const string HdriRoot = ArtRoot + "/HDRI";
        const string MatRoot = ArtRoot + "/Materials";

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        // ------------------------------------------------------------------ API

        public static Material Get(string key)
        {
            if (cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/M_{key}.mat");
            if (mat == null)
            {
                EnsureAll();
                mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/M_{key}.mat");
            }

            if (mat != null)
                cache[key] = mat;
            return mat;
        }

        [MenuItem("MEGATRONUS/Rebuild Material Library")]
        public static void RebuildMenu()
        {
            EnsureAll(force: true);
            EditorUtility.DisplayDialog("MEGATRONUS", "Material library rebuilt from CC0 assets.", "OK");
        }

        public static void EnsureAll(bool force = false)
        {
            AssetDatabase.Refresh();
            EnsureFolder(ArtRoot, "Materials");

            ConfigureTextureImports();
            GenerateMetallicSmoothnessMaps();
            GenerateWindowGridTexture();

            // --- PBR surface materials -------------------------------------
            CreatePbr("Concrete", "Concrete034", new Vector2(3f, 3f), 0.55f, null, force);
            CreatePbr("Brick", "Bricks090", new Vector2(4f, 4f), 0.5f, null, force);
            CreatePbr("Asphalt", "Asphalt012", new Vector2(10f, 10f), 0.45f, null, force);
            CreatePbr("AsphaltWet", "Asphalt012", new Vector2(10f, 10f), 0.97f,
                new Color(0.55f, 0.58f, 0.65f), force);
            CreatePbr("Pavers", "PavingStones128", new Vector2(8f, 8f), 0.55f, null, force);
            CreatePbr("Metal", "Metal032", new Vector2(2f, 2f), 0.85f, null, force, metallicFallback: 1f);
            CreatePbr("Techwear", "Fabric066", new Vector2(3f, 3f), 0.35f,
                new Color(0.16f, 0.18f, 0.22f), force);
            CreatePbr("DarkPlastic", "Plastic010", new Vector2(2f, 2f), 0.7f,
                new Color(0.12f, 0.13f, 0.15f), force);
            CreatePbr("Wood", "Fabric066", new Vector2(2f, 2f), 0.3f,
                new Color(0.45f, 0.3f, 0.18f), force);

            // Curtain wall facade (day: plain, night: emissive windows)
            CreatePbr("CurtainWall", "Facade018A", new Vector2(2f, 1f), 0.75f, null, force);
            var facadeNight = CreatePbr("CurtainWallNight", "Facade018A", new Vector2(2f, 1f), 0.75f, null, force);
            if (facadeNight != null)
            {
                var emis = LoadTex("Facade018A", "Emission");
                if (emis != null)
                {
                    facadeNight.SetTexture("_EmissionMap", emis);
                    facadeNight.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.55f) * 2.2f);
                    facadeNight.EnableKeyword("_EMISSION");
                    facadeNight.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    EditorUtility.SetDirty(facadeNight);
                }
            }

            // Emissive night windows (procedural grid)
            var windows = CreateBase("WindowsNight", force);
            if (windows != null)
            {
                windows.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.05f));
                var grid = AssetDatabase.LoadAssetAtPath<Texture2D>(TexRoot + "/WindowGrid.png");
                if (grid != null)
                {
                    windows.SetTexture("_EmissionMap", grid);
                    windows.SetColor("_EmissionColor", Color.white * 2.6f);
                    windows.EnableKeyword("_EMISSION");
                    windows.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
                windows.SetFloat("_Smoothness", 0.9f);
                EditorUtility.SetDirty(windows);
            }

            // Glass (transparent)
            var glass = CreateBase("Glass", force);
            if (glass != null)
            {
                glass.SetColor("_BaseColor", new Color(0.35f, 0.55f, 0.7f, 0.35f));
                glass.SetFloat("_Smoothness", 0.95f);
                glass.SetFloat("_Metallic", 0.2f);
                glass.SetFloat("_Surface", 1f);
                glass.SetFloat("_ZWrite", 0f);
                glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glass.SetOverrideTag("RenderType", "Transparent");
                glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                EditorUtility.SetDirty(glass);
            }

            // Neon emissives
            CreateNeon("NeonTeal", new Color(0.05f, 0.8f, 0.9f), new Color(0f, 1f, 1f) * 5f, force);
            CreateNeon("NeonMagenta", new Color(0.9f, 0.2f, 0.7f), new Color(1f, 0.2f, 0.8f) * 4.5f, force);
            CreateNeon("NeonGold", new Color(0.85f, 0.7f, 0.3f), new Color(1f, 0.85f, 0.3f) * 3f, force);
            CreateNeon("Foliage", new Color(0.2f, 0.45f, 0.22f), Color.black, force, emissive: false);
            CreateNeon("CyberAccent", new Color(0.05f, 0.7f, 0.9f), new Color(0f, 1f, 1f) * 3f, force);
            CreateNeon("Skin", new Color(0.78f, 0.62f, 0.52f), Color.black, force, emissive: false);

            // Skyboxes
            CreateSkybox("SkyDay", HdriRoot + "/day_sky.hdr", 1.0f, force);
            CreateSkybox("SkyNight", HdriRoot + "/night_sky.hdr", 1.0f, force);

            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------ import config

        static void ConfigureTextureImports()
        {
            if (!Directory.Exists(TexRoot))
                return;

            foreach (var file in Directory.GetFiles(TexRoot, "*_NormalGL.jpg", SearchOption.AllDirectories))
            {
                var path = file.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.SaveAndReimport();
                }
            }

            foreach (var hdr in new[] { HdriRoot + "/day_sky.hdr", HdriRoot + "/night_sky.hdr" })
            {
                var imp = AssetImporter.GetAtPath(hdr) as TextureImporter;
                if (imp != null && imp.maxTextureSize < 4096)
                {
                    imp.maxTextureSize = 4096;
                    imp.SaveAndReimport();
                }
            }
        }

        // ------------------------------------- roughness -> metallic-smoothness

        static void GenerateMetallicSmoothnessMaps()
        {
            if (!Directory.Exists(TexRoot))
                return;

            foreach (var dir in Directory.GetDirectories(TexRoot))
            {
                var set = Path.GetFileName(dir);
                var msPath = $"{TexRoot}/{set}/{set}_MS.png".Replace('\\', '/');
                if (File.Exists(msPath))
                    continue;

                var roughFile = Path.Combine(dir, $"{set}_2K-JPG_Roughness.jpg");
                if (!File.Exists(roughFile))
                    continue;

                var rough = LoadRaw(roughFile);
                Texture2D metal = null;
                var metalFile = Path.Combine(dir, $"{set}_2K-JPG_Metalness.jpg");
                if (File.Exists(metalFile))
                    metal = LoadRaw(metalFile);

                int size = Mathf.Min(1024, rough.width);
                var ms = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    float v = (float)y / (size - 1);
                    for (int x = 0; x < size; x++)
                    {
                        float u = (float)x / (size - 1);
                        byte r = (byte)(rough.GetPixelBilinear(u, v).r * 255f);
                        byte m = metal != null ? (byte)(metal.GetPixelBilinear(u, v).r * 255f) : (byte)0;
                        pixels[y * size + x] = new Color32(m, m, m, (byte)(255 - r));
                    }
                }
                ms.SetPixels32(pixels);
                ms.Apply();

                File.WriteAllBytes(msPath, ms.EncodeToPNG());
                Object.DestroyImmediate(ms);
                Object.DestroyImmediate(rough);
                if (metal != null) Object.DestroyImmediate(metal);

                AssetDatabase.ImportAsset(msPath);
                var imp = AssetImporter.GetAtPath(msPath) as TextureImporter;
                if (imp != null)
                {
                    imp.sRGBTexture = false;
                    imp.SaveAndReimport();
                }
            }
        }

        static Texture2D LoadRaw(string absoluteOrRelativePath)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            tex.LoadImage(File.ReadAllBytes(absoluteOrRelativePath));
            return tex;
        }

        // ------------------------------------------- procedural window grid

        static void GenerateWindowGridTexture()
        {
            var path = TexRoot + "/WindowGrid.png";
            if (File.Exists(path))
                return;

            Directory.CreateDirectory(TexRoot);
            const int size = 512;
            const int cols = 10, rows = 14;
            var rng = new System.Random(42);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            var off = new Color32(3, 4, 8, 255);
            for (int i = 0; i < px.Length; i++) px[i] = off;

            float cw = (float)size / cols, ch = (float)size / rows;
            for (int cy = 0; cy < rows; cy++)
            {
                for (int cx = 0; cx < cols; cx++)
                {
                    if (rng.NextDouble() > 0.55) continue;
                    bool warm = rng.NextDouble() < 0.7;
                    float k = 0.6f + (float)rng.NextDouble() * 0.4f;
                    var lit = warm
                        ? new Color(1f * k, 0.82f * k, 0.55f * k)
                        : new Color(0.65f * k, 0.85f * k, 1f * k);
                    var c32 = (Color32)lit;

                    int x0 = Mathf.RoundToInt(cx * cw + cw * 0.18f);
                    int x1 = Mathf.RoundToInt((cx + 1) * cw - cw * 0.18f);
                    int y0 = Mathf.RoundToInt(cy * ch + ch * 0.22f);
                    int y1 = Mathf.RoundToInt((cy + 1) * ch - ch * 0.22f);
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                            px[y * size + x] = c32;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        // --------------------------------------------------- material helpers

        static Texture2D LoadTex(string set, string map)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexRoot}/{set}/{set}_2K-JPG_{map}.jpg");
        }

        static Material CreateBase(string key, bool force)
        {
            var path = $"{MatRoot}/M_{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && !force)
                return mat;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            cache[key] = mat;
            return mat;
        }

        static Material CreatePbr(string key, string set, Vector2 tiling, float smoothness,
            Color? tint, bool force, float metallicFallback = 0f)
        {
            var mat = CreateBase(key, force);
            if (mat == null)
                return null;

            var color = LoadTex(set, "Color");
            var normal = LoadTex(set, "NormalGL");
            var ao = LoadTex(set, "AmbientOcclusion");
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexRoot}/{set}/{set}_MS.png");

            mat.SetColor("_BaseColor", tint ?? Color.white);
            if (color != null)
            {
                mat.SetTexture("_BaseMap", color);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                mat.SetFloat("_Metallic", metallicFallback);
            }
            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallicFallback > 0f ? metallicFallback : mat.GetFloat("_Metallic"));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material CreateNeon(string key, Color baseColor, Color emission, bool force, bool emissive = true)
        {
            var mat = CreateBase(key, force);
            if (mat == null)
                return null;

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", 0.75f);
            if (emissive)
            {
                mat.SetColor("_EmissionColor", emission);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void CreateSkybox(string key, string hdrPath, float exposure, bool force)
        {
            var path = $"{MatRoot}/M_{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var hdr = AssetDatabase.LoadAssetAtPath<Texture2D>(hdrPath);
            if (mat != null && !force && mat.GetTexture("_MainTex") == hdr)
            {
                cache[key] = mat;
                return;
            }

            var shader = Shader.Find("Skybox/Panoramic");
            if (shader == null)
                return;

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (hdr != null)
                mat.SetTexture("_MainTex", hdr);
            mat.SetFloat("_Exposure", exposure);
            EditorUtility.SetDirty(mat);
            cache[key] = mat;
        }

        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
