using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cypher.CharacterSystem
{
    /// <summary>
    /// Runtime entity-hierarchy assembler (the Cyberpunk-style pipeline):
    ///  - builds a bone map from the shared skeleton (Mixamo rig or primitive body),
    ///  - rebinds each skinned part's SkinnedMeshRenderer onto the shared bones
    ///    by bone-name remapping,
    ///  - attaches rigid props to bone sockets with fuzzy name matching,
    ///  - applies per-part MaterialPropertyBlock shader recipes (zero material
    ///    instances leaked),
    ///  - reference-counts live part instances and asks Unity to unload unused
    ///    assets when the last user of a part is gone or the scene swaps.
    /// </summary>
    public static class ModularCharacterAssembler
    {
        // ---------------------------------------------------- memory management
        static readonly Dictionary<CharacterPartDef, int> RefCounts = new Dictionary<CharacterPartDef, int>();
        static bool hooked;

        static void HookSceneUnload()
        {
            if (hooked) return;
            hooked = true;
            SceneManager.sceneUnloaded += _ =>
            {
                RefCounts.Clear();
                Resources.UnloadUnusedAssets();
            };
        }

        // ------------------------------------------------------------ assembly

        public class AssembledPart
        {
            public CharacterPartDef def;
            public GameObject instance; // null for MaterialRecipe parts
            public readonly List<Renderer> renderers = new List<Renderer>(); // what the shader driver animates
        }

        /// <summary>
        /// Assembles every preload part of the table onto the character root.
        /// Lazy (preload=false) parts are skipped until EquipPart is called.
        /// </summary>
        public static List<AssembledPart> Assemble(GameObject root, CharacterPartTable table)
        {
            HookSceneUnload();
            var result = new List<AssembledPart>();
            if (root == null || table == null) return result;

            var boneMap = BuildBoneMap(root.transform);

            foreach (var def in table.parts)
            {
                if (def == null || !def.preload) continue;
                var part = EquipPart(root, def, boneMap);
                if (part != null) result.Add(part);
            }

            Debug.Log($"[MEGATRONUS] Assembled '{table.characterName}': {result.Count} parts, " +
                      $"~{table.TotalMemoryHintKB()} KB budget, {boneMap.Count} bones mapped.");
            return result;
        }

        /// <summary>Equips one part (lazy load path). Bone map is rebuilt if not supplied.</summary>
        public static AssembledPart EquipPart(GameObject root, CharacterPartDef def,
            Dictionary<string, Transform> boneMap = null)
        {
            if (root == null || def == null) return null;
            boneMap ??= BuildBoneMap(root.transform);

            var part = new AssembledPart { def = def };

            switch (def.kind)
            {
                case CharacterPartKind.SkinnedMesh:
                    part.instance = EquipSkinned(root, def, boneMap);
                    break;
                case CharacterPartKind.RigidProp:
                    part.instance = EquipRigid(root, def, boneMap);
                    break;
                case CharacterPartKind.MaterialRecipe:
                    ApplyRecipeToExisting(root, def, part.renderers);
                    break;
            }

            if (part.instance != null)
            {
                part.renderers.AddRange(part.instance.GetComponentsInChildren<Renderer>(true));
                if (def.applyRecipe)
                    ApplyRecipe(part.instance, def);
            }

            RefCounts.TryGetValue(def, out int n);
            RefCounts[def] = n + 1;
            return part;
        }

        /// <summary>Removes a part instance; unloads unused assets when nobody uses the part anymore.</summary>
        public static void Unequip(AssembledPart part)
        {
            if (part == null || part.def == null) return;

            if (part.instance != null)
                Object.Destroy(part.instance);

            if (RefCounts.TryGetValue(part.def, out int n))
            {
                n--;
                if (n <= 0)
                {
                    RefCounts.Remove(part.def);
                    Resources.UnloadUnusedAssets(); // last user gone - release GPU/CPU copies
                }
                else RefCounts[part.def] = n;
            }
        }

        // ------------------------------------------------------- skinned parts

        static GameObject EquipSkinned(GameObject root, CharacterPartDef def,
            Dictionary<string, Transform> boneMap)
        {
            if (def.meshPrefab == null) return null;

            var instance = Object.Instantiate(def.meshPrefab, root.transform, false);
            instance.name = "Part_" + def.slotId;

            foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                // Rebind: remap every bone of the part onto the shared skeleton by name.
                var srcBones = smr.bones;
                var dstBones = new Transform[srcBones.Length];
                int missing = 0;

                for (int i = 0; i < srcBones.Length; i++)
                {
                    if (srcBones[i] != null && boneMap.TryGetValue(Normalize(srcBones[i].name), out var t))
                        dstBones[i] = t;
                    else
                        missing++;
                }

                if (missing > srcBones.Length / 2)
                {
                    // Skeleton mismatch (e.g. primitive fallback body) - keep the part
                    // as a static child rather than a broken skinned mess.
                    Debug.LogWarning($"[MEGATRONUS] Part '{def.slotId}': {missing}/{srcBones.Length} bones missing - attaching unskinned.");
                    continue;
                }

                smr.bones = dstBones;
                if (smr.rootBone != null && boneMap.TryGetValue(Normalize(smr.rootBone.name), out var newRoot))
                    smr.rootBone = newRoot;

                // Single combined bounds - avoids per-frame skinned bounds recompute.
                smr.updateWhenOffscreen = false;
                smr.localBounds = new Bounds(new Vector3(0f, 0.9f, 0f), new Vector3(2f, 2.2f, 2f));

                // Strip the part's own duplicate skeleton if it brought one.
                StripDuplicateSkeleton(instance, smr);
            }

            return instance;
        }

        static void StripDuplicateSkeleton(GameObject instance, SkinnedMeshRenderer smr)
        {
            // Anything in the part prefab that isn't a renderer holder is a duplicate
            // rig - delete it so the entity hierarchy stays flat and cheap.
            foreach (Transform child in instance.transform)
            {
                if (child.GetComponentInChildren<Renderer>(true) == null)
                    Object.Destroy(child.gameObject);
            }
        }

        // --------------------------------------------------------- rigid props

        static GameObject EquipRigid(GameObject root, CharacterPartDef def,
            Dictionary<string, Transform> boneMap)
        {
            if (def.meshPrefab == null) return null;

            Transform socket = FindSocket(boneMap, def.socketBone) ?? FindHumanSocket(root, def.socketBone);
            var instance = Object.Instantiate(def.meshPrefab);
            instance.name = "Part_" + def.slotId;

            if (socket != null)
            {
                instance.transform.SetParent(socket, false);
                instance.transform.localPosition = def.localPosition;
                instance.transform.localRotation = Quaternion.Euler(def.localEuler);
            }
            else
            {
                // Socket missing (primitive fallback body) - hang it off the root.
                instance.transform.SetParent(root.transform, false);
                instance.transform.localPosition = def.rootFallbackPosition;
                instance.transform.localRotation = Quaternion.Euler(def.rootFallbackEuler);
            }
            instance.transform.localScale = def.localScale;
            return instance;
        }

        static Transform FindSocket(Dictionary<string, Transform> boneMap, string socketBone)
        {
            if (string.IsNullOrEmpty(socketBone)) return null;
            string want = Normalize(socketBone);

            if (boneMap.TryGetValue(want, out var exact))
                return exact;

            foreach (var kv in boneMap)
                if (kv.Key.Contains(want))
                    return kv.Value;
            return null;
        }

        /// <summary>Socket names that are Humanoid bone names ("RightHand") resolve through the avatar,
        /// so rigs with their own naming (Quaternius "Fist.R", MetaHuman "hand_r") still get the prop.</summary>
        static Transform FindHumanSocket(GameObject root, string socketBone)
        {
            if (string.IsNullOrEmpty(socketBone) || !System.Enum.TryParse(socketBone, true, out HumanBodyBones bone)
                || bone == HumanBodyBones.LastBone)
                return null;
            var anim = root.GetComponentInChildren<Animator>();
            return anim != null && anim.isHuman ? anim.GetBoneTransform(bone) : null;
        }

        // ------------------------------------------------------ shader recipes

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public static void ApplyRecipe(GameObject target, CharacterPartDef def, float emissiveScale = 1f)
        {
            foreach (var r in target.GetComponentsInChildren<Renderer>(true))
                ApplyRecipeToRenderer(r, def, emissiveScale);
        }

        static void ApplyRecipeToExisting(GameObject root, CharacterPartDef def, List<Renderer> matched)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!string.IsNullOrEmpty(def.rendererNameContains) &&
                    !r.name.ToLowerInvariant().Contains(def.rendererNameContains.ToLowerInvariant()))
                    continue;
                if (r.name.StartsWith("Part_")) continue; // don't restyle other parts
                if (r.GetComponentInParent<ModularCharacterRig>() == null) continue; // stay on this character
                ApplyRecipeToRenderer(r, def, 1f);
                matched?.Add(r);
            }
        }

        public static void ApplyRecipeToRenderer(Renderer r, CharacterPartDef def, float emissiveScale)
        {
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, def.baseTint);
            block.SetColor(ColorId, def.baseTint);
            block.SetFloat(SmoothnessId, def.smoothness);
            block.SetFloat(MetallicId, def.metallic);
            if (def.emissiveIntensity > 0f)
                block.SetColor(EmissionId, def.emissiveColor * (def.emissiveIntensity * emissiveScale));
            r.SetPropertyBlock(block);

            if (def.trimShadowsAtDistance)
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; // LOD trimming handled by driver
        }

        // -------------------------------------------------------------- bones

        public static Dictionary<string, Transform> BuildBoneMap(Transform root)
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string key = Normalize(t.name);
                if (!map.ContainsKey(key))
                    map[key] = t;
            }
            return map;
        }

        static string Normalize(string boneName)
        {
            string n = boneName.ToLowerInvariant();
            int colon = n.LastIndexOf(':'); // strip "mixamorig:" style prefixes
            if (colon >= 0 && colon < n.Length - 1)
                n = n.Substring(colon + 1);
            return n.Replace(" ", "").Replace("_", "");
        }
    }
}
