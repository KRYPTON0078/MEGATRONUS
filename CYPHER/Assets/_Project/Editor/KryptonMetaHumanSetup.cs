using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Materials for the MetaHuman Krypton (Krypton_MH.fbx from tools/metahuman_to_unity.py).
    /// Slots follow the converter's naming: MH_Face / MH_Body -> MEGATRONUS/Skin, MH_Eye* -> MEGATRONUS/Eye,
    /// MH_Hair / MH_Brows / MH_Lashes / MH_Beard / MH_Mustache -> MEGATRONUS/Hair, everything else -> URP Lit.
    /// Textures live next to the FBX in Textures/<slot>_{BaseColor,Normal,Mask,RootTip}.png.
    /// </summary>
    public static class KryptonMetaHumanSetup
    {
        public const string FileName = "Krypton_MH";

        public static bool IsMetaHuman(string fbxPath) =>
            Path.GetFileNameWithoutExtension(fbxPath).Equals(FileName, System.StringComparison.OrdinalIgnoreCase);

        public static void ApplyMaterials(GameObject model, string fbxPath)
        {
            string dir = Path.GetDirectoryName(fbxPath).Replace('\\', '/');
            string texDir = dir + "/Textures";
            string matDir = dir + "/Materials";
            if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(dir, "Materials");

            var cache = new Dictionary<string, Material>();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string slot = mats[i] != null ? mats[i].name : r.name;
                    if (!cache.TryGetValue(slot, out var m))
                        cache[slot] = m = BuildMaterial(slot, texDir, matDir);
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
                if (r is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;
                    smr.skinnedMotionVectors = true; // TAA needs per-vertex motion for clean hair and lashes
                }
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            AssetDatabase.SaveAssets();

            if (model.GetComponent<Cypher.CharacterSystem.KryptonFaceLife>() == null)
                model.AddComponent<Cypher.CharacterSystem.KryptonFaceLife>();
        }

        static bool IsHair(string n)
        {
            n = n.ToLowerInvariant();
            return n.StartsWith("mh_hair") || n.StartsWith("mh_brows") || n.StartsWith("mh_lashes") ||
                   n.StartsWith("mh_beard") || n.StartsWith("mh_mustache");
        }

        static Material BuildMaterial(string slot, string texDir, string matDir)
        {
            string n = slot.ToLowerInvariant();
            string shaderName = n.StartsWith("mh_face") || n.StartsWith("mh_body") ? "MEGATRONUS/Skin"
                : n.StartsWith("mh_eye") ? "MEGATRONUS/Eye"
                : IsHair(n) ? "MEGATRONUS/Hair"
                : "Universal Render Pipeline/Lit";
            var shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit");

            string path = $"{matDir}/M_{slot}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            var baseMap = Tex($"{texDir}/{slot}_BaseColor.png", srgb: true, normal: false);
            var normal = Tex($"{texDir}/{slot}_Normal.png", srgb: false, normal: true);
            var mask = Tex($"{texDir}/{slot}_Mask.png", srgb: false, normal: false);
            var rootTip = Tex($"{texDir}/{slot}_RootTip.png", srgb: false, normal: false);

            if (baseMap != null) mat.SetTexture("_BaseMap", baseMap);
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mask != null && mat.HasProperty("_MaskMap")) mat.SetTexture("_MaskMap", mask);
            if (rootTip != null && mat.HasProperty("_RootTipMap")) mat.SetTexture("_RootTipMap", rootTip);

            if (shaderName == "MEGATRONUS/Hair")
            {
                mat.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.5f, 1f));
                if (n.StartsWith("mh_lashes") || n.StartsWith("mh_brows"))
                {
                    mat.SetFloat("_PrimaryExponent", 120f);
                    mat.SetColor("_PrimaryColor", new Color(0.12f, 0.12f, 0.12f));
                }
            }
            else if (shaderName == "Universal Render Pipeline/Lit")
            {
                mat.SetColor("_BaseColor", Color.white);
                if (n.StartsWith("mh_teeth"))
                    mat.SetFloat("_Smoothness", 0.7f);
                else if (n.StartsWith("mh_cloth"))
                    mat.SetFloat("_Smoothness", 0.15f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D Tex(string path, bool srgb, bool normal)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            bool dirty = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type) { imp.textureType = type; dirty = true; }
            if (!normal && imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; dirty = true; }
            if (imp.maxTextureSize != 4096) { imp.maxTextureSize = 4096; dirty = true; }
            if (imp.anisoLevel != 8) { imp.anisoLevel = 8; dirty = true; }
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
