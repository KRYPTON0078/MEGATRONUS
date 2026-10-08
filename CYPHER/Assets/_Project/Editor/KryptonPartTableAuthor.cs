#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using Cypher.CharacterSystem;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Authors Krypton part table: BoStaff + Zenitex-inspired military gear recipes
    /// (vest / pants / boots / gauntlets / shoulders) as MaterialPropertyBlock slots.
    /// </summary>
    public static class KryptonPartTableAuthor
    {
        const string CharactersDir = "Assets/_Project/Characters";
        const string PartsPrefabDir = "Assets/_Project/Prefabs/Parts";
        const string TablePath = CharactersDir + "/KryptonParts.asset";
        const string StaffPrefabPath = PartsPrefabDir + "/BoStaff.prefab";

        public static CharacterPartTable CreateOrUpdate()
        {
            EnsureFolders();

            var staffPrefab = BuildStaffPrefab();
            var table = AssetDatabase.LoadAssetAtPath<CharacterPartTable>(TablePath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<CharacterPartTable>();
                table.characterName = "Krypton";
                AssetDatabase.CreateAsset(table, TablePath);
            }

            table.parts.Clear();
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(TablePath).OfType<CharacterPartDef>())
                Object.DestroyImmediate(sub, true);

            var staff = NewPart(table, "BoStaff", CharacterPartKind.RigidProp);
            staff.meshPrefab = staffPrefab;
            staff.socketBone = "RightHand";
            staff.localEuler = new Vector3(0f, 0f, 90f);
            staff.rootFallbackPosition = new Vector3(0.5f, 1.05f, 0.12f);
            staff.rootFallbackEuler = new Vector3(0f, 0f, 52f);
            staff.applyRecipe = false;
            staff.trimShadowsAtDistance = true;
            staff.memoryHintKB = 128;

            // Soft identity recipe — do not force grey on textured bodies.
            var body = NewPart(table, "BodyIdentity", CharacterPartKind.MaterialRecipe);
            body.rendererNameContains = "___never_match___";
            body.baseTint = Color.white;
            body.smoothness = 0.4f;
            body.metallic = 0.1f;
            body.emissiveIntensity = 0f;
            body.memoryHintKB = 0;

            AddTrim(table, "Trim_Vest", "vest", new Color(0.18f, 0.2f, 0.16f), true);
            AddTrim(table, "Trim_Gauntlets", "gauntlet", new Color(0.12f, 0.13f, 0.14f), true);
            AddTrim(table, "Trim_Shoulders", "shoulder", new Color(0.12f, 0.13f, 0.14f), true);
            AddTrim(table, "Trim_Goggles", "goggle", new Color(0.05f, 0.08f, 0.1f), true);
            AddTrim(table, "Trim_Backpack", "backpack", new Color(0.2f, 0.22f, 0.16f), false);

            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            return table;
        }

        static void AddTrim(CharacterPartTable table, string slot, string match, Color baseTint, bool pulse)
        {
            var trim = NewPart(table, slot, CharacterPartKind.MaterialRecipe);
            trim.rendererNameContains = match;
            trim.baseTint = baseTint;
            trim.smoothness = 0.7f;
            trim.metallic = 0.8f;
            trim.emissiveColor = new Color(0.25f, 0.95f, 1f);
            trim.emissiveIntensity = pulse ? 1.6f : 0.4f;
            trim.pulseWithPowerStates = pulse;
            trim.memoryHintKB = 0;
        }

        static CharacterPartDef NewPart(CharacterPartTable table, string slot, CharacterPartKind kind)
        {
            var def = ScriptableObject.CreateInstance<CharacterPartDef>();
            def.name = slot;
            def.slotId = slot;
            def.kind = kind;
            AssetDatabase.AddObjectToAsset(def, table);
            table.parts.Add(def);
            return def;
        }

        static GameObject BuildStaffPrefab()
        {
            var temp = KryptonHumanoidBuilder.BuildStaffObject();
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, StaffPrefabPath);
            Object.DestroyImmediate(temp);

            var trail = prefab.GetComponentInChildren<TrailRenderer>(true);
            if (trail != null && trail.sharedMaterial != null &&
                !AssetDatabase.Contains(trail.sharedMaterial))
            {
                AssetDatabase.AddObjectToAsset(trail.sharedMaterial, StaffPrefabPath);
                AssetDatabase.SaveAssets();
            }
            return prefab;
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
                AssetDatabase.CreateFolder("Assets", "_Project");
            if (!AssetDatabase.IsValidFolder(CharactersDir))
                AssetDatabase.CreateFolder("Assets/_Project", "Characters");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
                AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
            if (!AssetDatabase.IsValidFolder(PartsPrefabDir))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Parts");
        }
    }
}
#endif
