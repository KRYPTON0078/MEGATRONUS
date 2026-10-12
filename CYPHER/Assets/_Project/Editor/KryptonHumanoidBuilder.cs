#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Cypher.Player;
using Cypher.UI;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Builds the Krypton prefab (Assets/_Project/Prefabs/Krypton.prefab).
    ///
    /// Preferred path: Mixamo FBX files dropped into
    /// Assets/_Project/Art/Characters/Krypton/ -> Humanoid rig, Animator
    /// Controller (idle/run/sprint blend + attack/dodge triggers), 1.80m scale,
    /// techwear PBR materials.
    ///
    /// Fallback path (no FBX yet): the 180cm primitive cyber-humanoid.
    /// Nothing breaks either way.
    /// </summary>
    public static class KryptonHumanoidBuilder
    {
        public const float HeightMeters = 1.80f;
        const string MixamoDir = "Assets/_Project/Art/Characters/Krypton";
        const string ControllerPath = MixamoDir + "/KryptonAnimator.controller";

        static readonly string[] AnimKeywords =
            { "idle", "walk", "run", "sprint", "fast", "jump", "punch", "hook", "dodge", "roll", "dying", "death", "die" };

        [MenuItem("MEGATRONUS/Rebuild Krypton From Mixamo")]
        public static void RebuildKryptonMenu()
        {
            var prefab = BuildAndSavePrefab("Assets/_Project/Prefabs/Krypton.prefab", null);
            bool mixamo = prefab != null && prefab.GetComponentInChildren<Animator>() != null;
            MegatronusNotify.Done(
                mixamo
                    ? "Krypton rebuilt from humanoid FBX (stride-matched locomotion, upper-body combat layer, foot IK, look-at, ragdoll).\nWASD turns you; camera follows.\nRun Rebuild Playable Demo."
                    : "No humanoid FBX in " + MixamoDir + "\nExpected Krypton_Body.fbx (Quaternius Soldier).\nBuilt primitive fallback.");
        }

        public static GameObject BuildAndSavePrefab(string prefabPath, System.Func<Color, bool, Color?, float, Material> createLit)
        {
            EnsurePrefabFolder();

            // Fallback chain: modular part table -> plain Mixamo body -> primitive body.
            GameObject root = TryBuildFromMixamo() ?? BuildPrimitiveBody();

            Cypher.CharacterSystem.CharacterPartTable table = null;
            try { table = KryptonPartTableAuthor.CreateOrUpdate(); }
            catch (System.Exception e)
            {
                Debug.LogWarning("[MEGATRONUS] Part table authoring failed - using legacy staff attach. " + e.Message);
            }

            if (table != null)
            {
                // Modular pipeline: ModularCharacterRig assembles staff + shader recipes
                // at runtime (lazy loads, bone sockets, MaterialPropertyBlocks).
                var rig = root.AddComponent<Cypher.CharacterSystem.ModularCharacterRig>();
                rig.SetTable(table);
            }
            else
            {
                AttachStaff(root); // legacy path - nothing breaks
            }

            AttachGameplay(root);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        /// <summary>
        /// Wukong-style bo staff with emissive tips and a swing TrailRenderer
        /// (CombatFeel finds "StaffTip" and pulses it during attacks).
        /// Attaches to the right hand bone on Mixamo bodies, else to the root.
        /// </summary>
        static void AttachStaff(GameObject root)
        {
            Transform mount = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var n = t.name.ToLowerInvariant();
                if (n.Contains("righthand") || (n.Contains("right") && n.Contains("hand")))
                {
                    mount = t;
                    break;
                }
            }

            var staff = BuildStaffObject();
            if (mount != null)
            {
                staff.transform.SetParent(mount, false);
                staff.transform.localPosition = Vector3.zero;
                staff.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            else
            {
                staff.transform.SetParent(root.transform, false);
                staff.transform.localPosition = new Vector3(0.5f, 1.05f, 0.12f);
                staff.transform.localRotation = Quaternion.Euler(0f, 0f, 52f);
            }
        }

        /// <summary>Standalone Wukong bo staff (shaft, glow tips, trail emitter). Used
        /// both by the legacy attach path and as the source for the modular part prefab.</summary>
        public static GameObject BuildStaffObject()
        {
            var staff = new GameObject("BoStaff");

            var metal = MaterialLibrary.Get("Metal");
            var glow = MaterialLibrary.Get("NeonTeal");

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "Shaft";
            shaft.transform.SetParent(staff.transform, false);
            shaft.transform.localScale = new Vector3(0.045f, 0.85f, 0.045f);
            Object.DestroyImmediate(shaft.GetComponent<Collider>());
            if (metal != null) shaft.GetComponent<Renderer>().sharedMaterial = metal;

            foreach (float y in new[] { 0.85f, -0.85f })
            {
                var tipBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                tipBall.name = "TipGlow";
                tipBall.transform.SetParent(staff.transform, false);
                tipBall.transform.localPosition = new Vector3(0f, y, 0f);
                tipBall.transform.localScale = Vector3.one * 0.09f;
                Object.DestroyImmediate(tipBall.GetComponent<Collider>());
                if (glow != null) tipBall.GetComponent<Renderer>().sharedMaterial = glow;
            }

            // Trail emitter at the top tip.
            var tip = new GameObject("StaffTip");
            tip.transform.SetParent(staff.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            var trail = tip.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.09f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.03f;
            trail.emitting = false;
            trail.startColor = new Color(0.3f, 1f, 1f, 0.9f);
            trail.endColor = new Color(0.3f, 1f, 1f, 0f);
            var trailShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                              ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (trailShader != null)
            {
                var tm = new Material(trailShader);
                if (tm.HasProperty("_BaseColor"))
                    tm.SetColor("_BaseColor", new Color(0.3f, 1f, 1f));
                trail.sharedMaterial = tm;
            }

            return staff;
        }

        public static GameObject SpawnFromPrefabOrBuild(Vector3 pos, System.Func<Color, bool, Color?, float, Material> createLit)
        {
            const string path = "Assets/_Project/Prefabs/Krypton.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                prefab = BuildAndSavePrefab(path, createLit);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = pos;
            instance.name = "Krypton";

            var cam = Camera.main;
            if (cam != null)
            {
                var follow = cam.GetComponent<SimpleFollowCamera>();
                if (follow == null)
                    follow = cam.gameObject.AddComponent<SimpleFollowCamera>();
                follow.SetTarget(instance.transform);
                cam.transform.SetParent(null);
            }

            return instance;
        }

        const string JammoAnimDir = "Assets/_Project/Art/Characters/Jammo/Animations";

        // ------------------------------------------------------------- Mixamo / Jammo humanoid

        static GameObject TryBuildFromMixamo()
        {
            if (!AssetDatabase.IsValidFolder(MixamoDir))
                return null;

            // Character body + Anims/** â€” never pick _Retired junk.
            var fbxPaths = Directory.GetFiles(MixamoDir, "*.fbx", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(MixamoDir, "*.FBX", SearchOption.AllDirectories))
                .Select(p => p.Replace('\\', '/'))
                .Where(p => !p.Contains("/_Retired/") && !p.Contains("\\_Retired\\"))
                .Where(p =>
                {
                    var n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                    return !n.Contains("jammo") && !n.Contains("samba");
                })
                .Distinct()
                .ToList();
            if (fbxPaths.Count == 0)
                return null;

            // Prefer the MetaHuman Krypton, then Quaternius Soldier body (Krypton_Body) / Remy / Aj.
            string charPath =
                fbxPaths.FirstOrDefault(KryptonMetaHumanSetup.IsMetaHuman)
                ?? fbxPaths.FirstOrDefault(p =>
                {
                    var n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                    return n == "krypton_body" || n.Contains("soldier_male") || n.Contains("remy")
                           || n.Contains("aj") || n == "ybot" || n == "xbot";
                })
                ?? fbxPaths.FirstOrDefault(p =>
                {
                    var n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                    return !p.Contains("/Anims/") && !AnimKeywords.Any(k => n.Contains(k));
                })
                ?? fbxPaths[0];

            var charAvatar = ConfigureHumanoid(charPath, sourceAvatar: null, keepMaterials: true);
            if (charAvatar == null)
            {
                Debug.LogWarning("[MEGATRONUS] Humanoid FBX found but no avatar could be created: " + charPath);
                return null;
            }

            // Animation FBX on a different skeleton (MetaHuman, Universal Animation Library, Mixamo) keep
            // their own avatars and retarget through Humanoid; only same-rig files copy the character's.
            bool metaHuman = KryptonMetaHumanSetup.IsMetaHuman(charPath);
            foreach (var p in fbxPaths.Where(p => p != charPath))
                ConfigureHumanoid(p, !metaHuman && SameSkeleton(p, charPath) ? charAvatar : null, keepMaterials: false);

            var charAsset = AssetDatabase.LoadAssetAtPath<GameObject>(charPath);
            var root = new GameObject("Krypton");
            var model = (GameObject)Object.Instantiate(charAsset);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            NormalizeHeight(model);
            if (metaHuman)
                KryptonMetaHumanSetup.ApplyMaterials(model, charPath);
            else if (!HasTexturedMaterials(model))
                ApplyTechwear(model);
            else
                EnsureUrpLitOnRenderers(model);

            var anim = model.GetComponent<Animator>();
            if (anim == null)
                anim = model.AddComponent<Animator>();
            anim.avatar = charAvatar;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var clips = new KryptonClipSet(fbxPaths, charPath);
            var profile = root.AddComponent<KryptonLocomotionProfile>();
            if (clips.HasMixamoCombat)
            {
                BuildActionRig(anim, clips, profile);
                if (anim.isHuman)
                    model.AddComponent<KryptonBodyIK>();
                Debug.Log($"[MEGATRONUS] Krypton built from humanoid {Path.GetFileName(charPath)} with the Mixamo action set " +
                          $"({clips.Mx.Count} clips; stride walk={profile.walkClipSpeed:F2} run={profile.runClipSpeed:F2} " +
                          $"top={profile.sprintClipSpeed:F2} m/s)");
                return root;
            }
            float walk = MeasureStrideSpeed(anim, clips.Walk);
            float run = MeasureStrideSpeed(anim, clips.Run);
            float sprint = MeasureStrideSpeed(anim, clips.Sprint);
            if (walk > 0.3f) profile.walkClipSpeed = Mathf.Clamp(walk, 0.7f, 2.2f);
            if (run > 0.3f) profile.runClipSpeed = Mathf.Clamp(run, profile.walkClipSpeed + 1f, 6f);
            else profile.runClipSpeed = Mathf.Max(profile.runClipSpeed, profile.walkClipSpeed * 2.4f);
            profile.sprintClipSpeed = sprint > 0.3f
                ? Mathf.Clamp(sprint, profile.runClipSpeed + 0.8f, 10f)
                : profile.runClipSpeed;
            SamplePose(anim, clips.Idle, 0f);

            anim.runtimeAnimatorController = BuildAnimatorController(clips, profile);
            if (anim.isHuman)
                model.AddComponent<KryptonBodyIK>();

            Debug.Log($"[MEGATRONUS] Krypton built from humanoid {Path.GetFileName(charPath)} " +
                      $"(avatar valid={charAvatar.isValid}, clips: {clips.Describe()}, " +
                      $"stride walk={profile.walkClipSpeed:F2} run={profile.runClipSpeed:F2} " +
                      $"sprint={profile.sprintClipSpeed:F2} m/s)");
            return root;
        }

        static bool HasTexturedMaterials(GameObject model)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.mainTexture != null) return true;
                    if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) return true;
                }
            }
            return false;
        }

        internal static void EnsureUrpLitOnRenderers(GameObject model)
        {
            // Jammo ships Built-in materials; remap to URP Lit while keeping textures.
            var urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (urp == null) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    if (src.shader != null && src.shader.name.Contains("Universal Render Pipeline"))
                        continue;
                    var dst = new Material(urp);
                    dst.name = src.name + "_URP";
                    Texture tex = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : src.mainTexture;
                    Color col = src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
                    if (dst.HasProperty("_BaseMap") && tex != null) dst.SetTexture("_BaseMap", tex);
                    if (dst.HasProperty("_BaseColor")) dst.SetColor("_BaseColor", col);
                    if (src.HasProperty("_BumpMap") && dst.HasProperty("_BumpMap"))
                        dst.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
                    mats[i] = dst;
                }
                r.sharedMaterials = mats;
            }
        }

        internal static Avatar ConfigureHumanoid(string fbxPath, Avatar sourceAvatar, bool keepMaterials)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
                return null;

            bool dirty = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                dirty = true;
            }

            if (sourceAvatar != null && importer.sourceAvatar != sourceAvatar)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = sourceAvatar;
                dirty = true;
            }
            else if (sourceAvatar == null && importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                dirty = true;
            }

            if (sourceAvatar == null && ApplyExplicitHumanMap(importer, fbxPath))
            {
                importer.SaveAndReimport();
                dirty = false;
            }

            // Loop locomotion clips by take/clip name (Quaternius multi-take FBX). Root motion is baked
            // into the pose: the CharacterController moves Krypton, so the body must stay on the root.
            var clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                foreach (var c in clips)
                {
                    int bar = c.name.LastIndexOf('|');
                    if (bar >= 0) c.name = c.name.Substring(bar + 1);
                    // Mixamo exports name every take "mixamo.com": name the clip after its file instead.
                    if (c.name == "mixamo.com" || clips.Length == 1 && c.name.StartsWith("Take"))
                        c.name = MixamoClipName(fbxPath);
                    var cn = c.name.ToLowerInvariant();
                    bool oneShot = cn.Contains("stop") || cn.Contains("turn") || cn.Contains("death")
                                   || cn.Contains("attack") || cn.Contains("getup");
                    bool shouldLoop = !oneShot && (cn.EndsWith("_loop") || cn.Contains("idle") || cn.Contains("walk")
                                      || cn.Contains("run") || cn.Contains("sprint") || cn.Contains("jog")
                                      || cn.Contains("fast"));
                    c.loopTime = shouldLoop;
                    c.loopPose = shouldLoop;
                    // A pivot clip turns the body; the controller turns the transform, so its root yaw is discarded.
                    c.lockRootRotation = !cn.Contains("turn180");
                    c.keepOriginalOrientation = false;
                    c.lockRootHeightY = true;
                    c.keepOriginalPositionY = true;
                    c.lockRootPositionXZ = true;
                    c.keepOriginalPositionXZ = true;
                }
                var current = importer.clipAnimations;
                bool same = current != null && current.Length == clips.Length;
                for (int i = 0; same && i < clips.Length; i++)
                    same = current[i].name == clips[i].name && current[i].loopTime == clips[i].loopTime
                           && current[i].lockRootRotation == clips[i].lockRootRotation
                           && current[i].lockRootHeightY && current[i].lockRootPositionXZ;
                if (!same)
                {
                    importer.clipAnimations = clips;
                    dirty = true;
                }
            }

            if (keepMaterials)
            {
                if (importer.materialImportMode == ModelImporterMaterialImportMode.None)
                {
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    dirty = true;
                }
            }
            else if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                dirty = true;
            }

            if (dirty)
                importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Avatar>().FirstOrDefault();
        }

        /// <summary>"Anims/Mixamo/mx_kick_high.fbx" -> "kick_high"; "Monsters/Mutant/Mutant_roar.fbx" -> "Mutant_roar".</summary>
        public static string MixamoClipName(string fbxPath)
        {
            var n = Path.GetFileNameWithoutExtension(fbxPath);
            return n.StartsWith("mx_") ? n.Substring(3) : n;
        }

        static bool SameSkeleton(string fbxA, string fbxB)
        {
            var a = AssetDatabase.LoadAssetAtPath<GameObject>(fbxA);
            var b = AssetDatabase.LoadAssetAtPath<GameObject>(fbxB);
            if (a == null || b == null)
                return false;
            var na = new HashSet<string>(a.GetComponentsInChildren<Transform>(true).Skip(1).Select(t => t.name));
            var nb = new HashSet<string>(b.GetComponentsInChildren<Transform>(true).Skip(1).Select(t => t.name));
            int shared = na.Count(nb.Contains);
            return shared >= 0.8f * Mathf.Max(na.Count, nb.Count);
        }

        // Quaternius rigs (re-exported by tools/quaternius_reexport.py) defeat Unity's auto-mapping:
        // the pelvis is 'Pelvis', the bone called 'Hips' is the lower spine, and hands are 'Fist'.
        static readonly string[,] QuaterniusHumanMap =
        {
            { "Hips", "Pelvis" }, { "Spine", "Hips" }, { "Chest", "Abdomen" }, { "UpperChest", "Torso" },
            { "Neck", "Neck" }, { "Head", "Head" },
            { "LeftShoulder", "Shoulder.L" }, { "LeftUpperArm", "UpperArm.L" },
            { "LeftLowerArm", "LowerArm.L" }, { "LeftHand", "Fist.L" },
            { "RightShoulder", "Shoulder.R" }, { "RightUpperArm", "UpperArm.R" },
            { "RightLowerArm", "LowerArm.R" }, { "RightHand", "Fist.R" },
            { "LeftUpperLeg", "UpperLeg.L" }, { "LeftLowerLeg", "LowerLeg.L" }, { "LeftFoot", "Foot.L" },
            { "RightUpperLeg", "UpperLeg.R" }, { "RightLowerLeg", "LowerLeg.R" }, { "RightFoot", "Foot.R" },
        };

        // MetaHuman (Krypton_MH from tools/metahuman_to_unity.py): UE mannequin names among ~1100 twist,
        // corrective and FACIAL_* joints that Unity's auto-mapper would otherwise pick from. Face joints stay unmapped.
        static readonly string[,] MetaHumanHumanMap = BuildMetaHumanMap();

        static string[,] BuildMetaHumanMap()
        {
            var map = new List<(string human, string bone)>
            {
                ("Hips", "pelvis"), ("Spine", "spine_01"), ("Chest", "spine_03"), ("UpperChest", "spine_05"),
                ("Neck", "neck_01"), ("Head", "head"),
            };
            foreach (var (side, s) in new[] { ("Left", "l"), ("Right", "r") })
            {
                map.Add(($"{side}Shoulder", $"clavicle_{s}"));
                map.Add(($"{side}UpperArm", $"upperarm_{s}"));
                map.Add(($"{side}LowerArm", $"lowerarm_{s}"));
                map.Add(($"{side}Hand", $"hand_{s}"));
                map.Add(($"{side}UpperLeg", $"thigh_{s}"));
                map.Add(($"{side}LowerLeg", $"calf_{s}"));
                map.Add(($"{side}Foot", $"foot_{s}"));
                map.Add(($"{side}Toes", $"ball_{s}"));
                foreach (var (finger, bone) in new[] { ("Thumb", "thumb"), ("Index", "index"), ("Middle", "middle"),
                                                       ("Ring", "ring"), ("Little", "pinky") })
                {
                    map.Add(($"{side} {finger} Proximal", $"{bone}_01_{s}"));
                    map.Add(($"{side} {finger} Intermediate", $"{bone}_02_{s}"));
                    map.Add(($"{side} {finger} Distal", $"{bone}_03_{s}"));
                }
            }
            var result = new string[map.Count, 2];
            for (int i = 0; i < map.Count; i++) { result[i, 0] = map[i].human; result[i, 1] = map[i].bone; }
            return result;
        }

        static string MapBone(string[,] map, string human)
        {
            for (int i = 0; i < map.GetLength(0); i++)
                if (map[i, 0] == human) return map[i, 1];
            return null;
        }

        /// <summary>The model's rest skeleton with arms straightened sideways and legs straight down.</summary>
        static SkeletonBone[] TPoseSkeleton(GameObject prefab, string[,] map)
        {
            var inst = (GameObject)Object.Instantiate(prefab);
            inst.name = prefab.name;
            try
            {
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var all = inst.GetComponentsInChildren<Transform>(true);
                Transform Bone(string human)
                {
                    string n = MapBone(map, human);
                    return n == null ? null : all.FirstOrDefault(t => t.name == n);
                }
                var lateral = Vector3.ProjectOnPlane(
                    Bone("RightUpperLeg").position - Bone("LeftUpperLeg").position, Vector3.up).normalized;
                foreach (var (side, sign) in new[] { ("Left", -1f), ("Right", 1f) })
                {
                    var outward = lateral * sign;
                    Align(Bone(side + "UpperArm"), Bone(side + "LowerArm"), outward);
                    Align(Bone(side + "LowerArm"), Bone(side + "Hand"), outward);
                    Align(Bone(side + "Hand"), Bone(side + " Middle Proximal"), outward);
                    Align(Bone(side + "UpperLeg"), Bone(side + "LowerLeg"), Vector3.down);
                    Align(Bone(side + "LowerLeg"), Bone(side + "Foot"), Vector3.down);
                }
                return all.Select(t => new SkeletonBone
                {
                    name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale,
                }).ToArray();
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        static void Align(Transform bone, Transform child, Vector3 direction)
        {
            if (bone == null || child == null) return;
            var current = child.position - bone.position;
            if (current.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(current.normalized, direction) * bone.rotation;
        }

        /// <summary>Writes an explicit HumanDescription for known non-Mixamo rigs. True when it changed.</summary>
        static bool ApplyExplicitHumanMap(ModelImporter importer, string fbxPath)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (go == null)
                return false;
            var transforms = go.GetComponentsInChildren<Transform>(true);
            var names = new HashSet<string>(transforms.Select(t => t.name));
            var map = new[] { MetaHumanHumanMap, QuaterniusHumanMap }.FirstOrDefault(m =>
            {
                for (int i = 0; i < m.GetLength(0); i++)
                    if (!names.Contains(m[i, 1])) return false;
                return true;
            });
            if (map == null)
                return false;
            int count = map.GetLength(0);
            // A foot outside its leg chain means the FBX predates the re-export; mapping cannot help.
            var foot = transforms.First(t => t.name == MapBone(map, "LeftFoot"));
            if (foot.parent == null || foot.parent.name != MapBone(map, "LeftLowerLeg"))
            {
                Debug.LogWarning("[MEGATRONUS] " + fbxPath + " has IK-parented feet; re-export it with tools/quaternius_reexport.py.");
                return false;
            }

            // MetaHumans bind in an A-pose; Humanoid retargeting measures muscles from the reference pose, so an
            // A-pose reference over-rotates every clip's arms into the chest. Reference the same rig in T-pose.
            var skeleton = map == MetaHumanHumanMap
                ? TPoseSkeleton(go, map)
                : transforms.Select(t => new SkeletonBone
                {
                    name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale,
                }).ToArray();

            var desc = importer.humanDescription;
            bool same = desc.human != null && desc.human.Length == count;
            for (int i = 0; same && i < count; i++)
                same = desc.human.Any(h => h.humanName == map[i, 0] && h.boneName == map[i, 1]);
            string arm = MapBone(map, "LeftUpperArm");
            var oldArm = (desc.skeleton ?? new SkeletonBone[0]).Where(b => b.name == arm).ToArray();
            var newArm = skeleton.First(b => b.name == arm);
            same &= oldArm.Length == 1 && Quaternion.Angle(oldArm[0].rotation, newArm.rotation) < 0.5f;
            if (same)
                return false;

            var human = new HumanBone[count];
            for (int i = 0; i < count; i++)
            {
                human[i] = new HumanBone { humanName = map[i, 0], boneName = map[i, 1] };
                human[i].limit.useDefaultValues = true;
            }
            desc.human = human;
            desc.skeleton = skeleton;
            desc.hasTranslationDoF = false;
            importer.humanDescription = desc;
            return true;
        }

        /// <summary>Resolves Krypton's clips across the character FBX, extra animation FBX and the Jammo fallback.</summary>
        sealed class KryptonClipSet
        {
            public readonly AnimationClip Idle, Walk, Run, Sprint, JumpStart, Jump, JumpLand,
                AttackHeavy, Dodge, Hit, Die;
            /// <summary>Light-attack chain (KryptonCombat's 3-hit combo); at least one entry when any strike exists.</summary>
            public readonly AnimationClip[] Combo;
            /// <summary>Mixamo action set from Anims/Mixamo/mx_*.fbx, keyed by clip name (jab, kick_high, roll...).</summary>
            public readonly Dictionary<string, AnimationClip> Mx = new Dictionary<string, AnimationClip>();
            public bool HasMixamoCombat => Mx.ContainsKey("jab") && Mx.ContainsKey("kick_roundhouse") && Mx.ContainsKey("run");
            public AnimationClip Mix(string key) => Mx.TryGetValue(key, out var c) ? c : null;
            readonly List<string> fbxPaths;
            readonly string charPath;

            // Universal Animation Library names come first (realistic mocap-style clips), then Mixamo and
            // the character's own takes (Quaternius), then the Jammo fallback.
            public KryptonClipSet(List<string> fbxPaths, string charPath)
            {
                this.fbxPaths = fbxPaths;
                this.charPath = charPath;
                foreach (var p in fbxPaths.Where(p => p.Contains("/Anims/Mixamo/")))
                {
                    var clip = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()
                        .FirstOrDefault(c => !c.name.StartsWith("__preview"));
                    if (clip != null) Mx[MixamoClipName(p)] = clip;
                }
                // Generic lookups below must keep resolving to the Universal Animation Library takes.
                fbxPaths = fbxPaths.Where(p => !p.Contains("/Anims/Mixamo/")).ToList();
                this.fbxPaths = fbxPaths;
                Idle = Find("idle_loop") ?? Find("idle") ?? Find("standing")
                       ?? AssetDatabase.LoadAllAssetsAtPath(charPath).OfType<AnimationClip>()
                           .FirstOrDefault(c => !c.name.StartsWith("__preview"));
                Walk = Find("walk_loop") ?? Find("walk") ?? Idle;
                Run = Find("jog_fwd_loop") ?? Find("run") ?? Find("jog") ?? Walk;
                Sprint = Find("sprint_loop") ?? Find("sprint", "fast");
                Jump = Find("jump_loop") ?? Find("jump") ?? Find("fall");
                JumpStart = Find("jump_start");
                JumpLand = Find("jump_land");
                var strikes = new[]
                {
                    Find("sword_regular_a"), Find("sword_regular_b"), Find("sword_regular_c"),
                };
                Combo = strikes.Any(s => s != null)
                    ? strikes.Where(s => s != null).ToArray()
                    : new[] { Find("punch_jab") ?? Find("punch") ?? Find("attack") }.Where(s => s != null).ToArray();
                AttackHeavy = Find("sword_attack") ?? Find("melee_hook") ?? Find("swordslash") ?? Find("punch_cross")
                              ?? Find("hook") ?? Combo.FirstOrDefault();
                Dodge = Find("roll") ?? Find("dodge") ?? Combo.FirstOrDefault();
                Hit = Find("hit_chest") ?? Find("recievehit", "receivehit") ?? Find("hitreaction", "hit reaction");
                Die = Find("death01") ?? Find("dying", "death", "die");
            }

            public string Describe() =>
                string.Join(", ", new[] { Idle, Walk, Run, Sprint, JumpStart, Jump, JumpLand, AttackHeavy, Dodge, Hit, Die }
                    .Concat(Combo).Where(c => c != null).Select(c => c.name).Distinct());

            // Dedicated animation FBX before the character's own takes.
            IEnumerable<AnimationClip> FbxClips() =>
                fbxPaths.OrderBy(p => p == charPath ? 1 : 0)
                    .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                    .Where(c => !c.name.StartsWith("__preview"));

            AnimationClip Find(params string[] keys)
            {
                // Exact take name first, so 'Run' wins over 'Run_Carry' and 'Walk' over 'Walk_Carry'.
                var clips = FbxClips().ToList();
                var exact = clips.FirstOrDefault(c => keys.Any(k => c.name.ToLowerInvariant() == k));
                if (exact != null)
                    return exact;
                var partial = clips.Where(c => keys.Any(k => c.name.ToLowerInvariant().Contains(k)))
                    .OrderBy(c => c.name.Length).FirstOrDefault();
                if (partial != null)
                    return partial;

                // Filename keyword fallback (dedicated Idle.fbx / Walk.fbx dumps).
                foreach (var p in fbxPaths)
                {
                    var n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                    if (!keys.Any(k => n.Contains(k))) continue;
                    var clip = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()
                        .FirstOrDefault(c => !c.name.StartsWith("__preview"));
                    if (clip != null) return clip;
                }

                if (AssetDatabase.IsValidFolder(JammoAnimDir))
                {
                    foreach (var g in AssetDatabase.FindAssets("t:AnimationClip", new[] { JammoAnimDir }))
                    {
                        var path = AssetDatabase.GUIDToAssetPath(g);
                        var n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                        if (!keys.Any(k => n.Contains(k))) continue;
                        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                        if (clip != null) return clip;
                    }
                }
                return null;
            }
        }

        /// <summary>
        /// Ground speed a locomotion clip was authored for (m/s at Krypton's scale): the planted foot
        /// slides backwards relative to the root at exactly the speed the body should travel.
        /// </summary>
        static float MeasureStrideSpeed(Animator animator, AnimationClip clip)
        {
            if (clip == null || !clip.humanMotion || !animator.isHuman || clip.length <= 0f)
                return 0f;
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (left == null || right == null)
                return 0f;

            const int samples = 120;
            float dt = clip.length / samples;
            var l = new Vector3[samples + 1];
            var r = new Vector3[samples + 1];
            var graph = PlayableGraph.Create("KryptonStride");
            try
            {
                var output = AnimationPlayableOutput.Create(graph, "Stride", animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(true);
                output.SetSourcePlayable(playable);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                for (int i = 0; i <= samples; i++)
                {
                    playable.SetTime(i * dt);
                    graph.Evaluate();
                    l[i] = animator.transform.InverseTransformPoint(left.position);
                    r[i] = animator.transform.InverseTransformPoint(right.position);
                }
            }
            finally
            {
                graph.Destroy();
            }

            // Median, not mean: stylised cycles snap the planted foot through part of the contact.
            float ground = Mathf.Min(l.Min(p => p.y), r.Min(p => p.y));
            float scale = animator.transform.lossyScale.y;
            float contact = 0.04f / Mathf.Max(scale, 1e-4f);
            var speeds = new List<float>();
            for (int i = 1; i <= samples; i++)
            {
                bool leftDown = l[i].y <= r[i].y;
                var cur = leftDown ? l : r;
                if (cur[i].y > ground + contact || cur[i - 1].y > ground + contact)
                    continue;
                var d = cur[i] - cur[i - 1];
                d.y = 0f;
                speeds.Add(d.magnitude * scale / dt);
            }
            if (speeds.Count == 0)
                return 0f;
            speeds.Sort();
            return speeds[speeds.Count / 2];
        }

        static void SamplePose(Animator animator, AnimationClip clip, float time)
        {
            if (clip == null || !animator.isHuman)
                return;
            var graph = PlayableGraph.Create("KryptonPose");
            try
            {
                var output = AnimationPlayableOutput.Create(graph, "Pose", animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(playable);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                playable.SetTime(time);
                graph.Evaluate();
            }
            finally
            {
                graph.Destroy();
            }
        }

        // ------------------------------------------------------------- Mixamo action rig

        static readonly HashSet<string> LocomotionKeys = new HashSet<string>
            { "idle", "fight_idle", "fight_idle_bounce", "jog", "run", "fast_run", "sprint" };

        /// <summary>States the clip holds on its last frame until code moves on (no automatic exit).</summary>
        static readonly HashSet<string> HoldKeys = new HashSet<string> { "death", "knockdown", "block" };

        static readonly HashSet<string> StrikeKeys = new HashSet<string>
        {
            "jab", "cross", "hook", "lead_hook", "uppercut", "elbow", "knee", "punch_combo", "finisher_knee",
            "kick_front", "kick_roundhouse", "kick_side", "kick_low", "kick_high", "kick_spinback", "kick_thrust",
            "kick_hurricane", "kick_flying", "kick_spinflip", "leg_sweep",
        };

        const string TimingsPath = "Assets/_Project/Resources/Combat/KryptonTimings.asset";

        /// <summary>Stride-matched run ladder (walk, jog, run, fast run, sprint), the action controller and baked strike timings.</summary>
        static void BuildActionRig(Animator anim, KryptonClipSet clips, KryptonLocomotionProfile profile)
        {
            var idle = clips.Mix("idle") ?? clips.Idle;
            var fight = clips.Mix("fight_idle_bounce") ?? clips.Mix("fight_idle");

            var ladder = new List<(AnimationClip clip, float speed)>();
            void Rung(AnimationClip c, float min, float max)
            {
                if (c == null) return;
                float s = MeasureStrideSpeed(anim, c);
                if (s > 0.3f) ladder.Add((c, Mathf.Clamp(s, min, max)));
            }
            Rung(clips.Walk != clips.Idle ? clips.Walk : null, 0.7f, 2.4f);
            Rung(clips.Mix("jog"), 1.8f, 5f);
            Rung(clips.Mix("run"), 2.8f, 7.5f);
            Rung(clips.Mix("fast_run"), 3.5f, 9.5f);
            Rung(clips.Mix("sprint"), 4.5f, 12f);
            ladder = ladder.OrderBy(r => r.speed).ToList();
            for (int i = ladder.Count - 1; i > 0; i--)
                if (ladder[i].speed - ladder[i - 1].speed < 0.35f) ladder.RemoveAt(i);
            if (ladder.Count == 0) ladder.Add((clips.Run ?? idle, 4f));

            profile.walkClipSpeed = ladder[0].speed;
            profile.runClipSpeed = ladder.Count > 1 ? ladder[ladder.Count - 2].speed : ladder[0].speed;
            profile.sprintClipSpeed = ladder[ladder.Count - 1].speed;
            profile.maxOverspeedRate = 1.7f;

            SamplePose(anim, idle, 0f);
            anim.runtimeAnimatorController = BuildActionController(clips, ladder, idle, fight);
            BakeTimings(anim, clips);
            Debug.Log("[MEGATRONUS] Run ladder: " + string.Join(", ", ladder.Select(r => $"{r.clip.name}={r.speed:F2}")));
        }

        static AnimatorController BuildActionController(KryptonClipSet clips, List<(AnimationClip clip, float speed)> ladder,
            AnimationClip idle, AnimationClip fight)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            foreach (var p in new[] { "Speed", "LocoRate", "Combat", "ActRate" })
                controller.AddParameter(p, AnimatorControllerParameterType.Float);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Bool);
            var ps = controller.parameters;
            foreach (var p in ps)
                if (p.name == "LocoRate" || p.name == "ActRate") p.defaultFloat = 1f;
            controller.parameters = ps;

            var sm = controller.layers[0].stateMachine;

            Motion stance = idle;
            if (fight != null)
            {
                var idleTree = new BlendTree { name = "Stance", blendType = BlendTreeType.Simple1D, blendParameter = "Combat", useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(idleTree, controller);
                idleTree.AddChild(idle, 0f);
                idleTree.AddChild(fight, 1f);
                stance = idleTree;
            }
            var tree = new BlendTree { name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(stance, 0f);
            foreach (var r in ladder)
                tree.AddChild(r.clip, r.speed);

            var loco = sm.AddState("Locomotion");
            loco.motion = tree;
            loco.speedParameter = "LocoRate";
            loco.speedParameterActive = true;
            loco.iKOnFeet = true;
            sm.defaultState = loco;

            if (clips.Jump != null)
            {
                var air = sm.AddState("Jump");
                air.motion = clips.Jump;
                air.iKOnFeet = true;
                var entry = air;
                if (clips.JumpStart != null)
                {
                    entry = sm.AddState("JumpStart");
                    entry.motion = clips.JumpStart;
                    entry.speed = 1.3f;
                    var up = entry.AddTransition(air);
                    up.hasExitTime = true; up.exitTime = 0.8f; up.duration = 0.1f;
                }
                var go = loco.AddTransition(entry);
                go.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
                go.hasExitTime = false; go.duration = 0.08f;
                var landTarget = loco;
                if (clips.JumpLand != null)
                {
                    landTarget = sm.AddState("JumpLand");
                    landTarget.motion = clips.JumpLand;
                    landTarget.speed = 1.4f;
                    landTarget.iKOnFeet = true;
                    var settle = landTarget.AddTransition(loco);
                    settle.hasExitTime = true; settle.exitTime = 0.55f; settle.duration = 0.15f;
                    var runOut = landTarget.AddTransition(loco);
                    runOut.AddCondition(AnimatorConditionMode.Greater, ladder[0].speed, "Speed");
                    runOut.hasExitTime = false; runOut.duration = 0.2f;
                }
                foreach (var a in new[] { entry, air }.Distinct())
                {
                    var land = a.AddTransition(landTarget);
                    land.AddCondition(AnimatorConditionMode.IfNot, 0f, "Jump");
                    land.hasExitTime = false; land.duration = 0.08f;
                }
            }

            AnimatorState Action(string name, AnimationClip clip, bool mirror = false)
            {
                var st = sm.AddState(name);
                st.motion = clip;
                st.mirror = mirror;
                st.speedParameter = "ActRate";
                st.speedParameterActive = true;
                st.iKOnFeet = true;
                st.writeDefaultValues = true;
                if (!HoldKeys.Contains(name))
                {
                    var exit = st.AddTransition(loco);
                    exit.hasExitTime = true;
                    exit.exitTime = name.StartsWith("hit") ? 0.85f : 0.92f;
                    exit.duration = 0.15f;
                }
                return st;
            }

            foreach (var kv in clips.Mx.OrderBy(k => k.Key))
            {
                if (LocomotionKeys.Contains(kv.Key)) continue;
                Action(kv.Key, kv.Value);
            }
            if (clips.Mx.TryGetValue("dodge_right", out var dodgeRight))
                Action("dodge_left", dodgeRight, mirror: true);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        static void BakeTimings(Animator anim, KryptonClipSet clips)
        {
            EnsureFolder("Assets/_Project/Resources/Combat");
            var table = AssetDatabase.LoadAssetAtPath<Cypher.Combat.ClipTimingTable>(TimingsPath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<Cypher.Combat.ClipTimingTable>();
                AssetDatabase.CreateAsset(table, TimingsPath);
            }
            table.entries.Clear();
            foreach (var kv in clips.Mx.OrderBy(k => k.Key))
            {
                var e = new Cypher.Combat.ClipTimingTable.Entry { state = kv.Key, length = kv.Value.length, hit = kv.Value.length * 0.4f };
                if (StrikeKeys.Contains(kv.Key))
                {
                    bool legs = kv.Key.StartsWith("kick") || kv.Key.StartsWith("knee") || kv.Key.StartsWith("leg_") || kv.Key == "finisher_knee";
                    var (hit, limb, reach) = AnalyzeStrike(anim, kv.Value, legs);
                    e.hit = hit;
                    e.limb = limb;
                    e.reach = reach;
                }
                table.entries.Add(e);
            }
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            Debug.Log("[MEGATRONUS] Strike timings: " + string.Join(", ",
                table.entries.Where(x => StrikeKeys.Contains(x.state)).Select(x => $"{x.state}@{x.hit:F2}/{x.length:F2}s {x.limb} {x.reach:F2}m")));
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static readonly HumanBodyBones[] StrikeLimbs =
        {
            HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
            HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
        };

        /// <summary>
        /// Impact frame of a strike: the moment a hand, foot or knee is furthest from the hips horizontally,
        /// relative to where it started (so guard-up idles do not count as reach). Reach is in metres.
        /// </summary>
        public static (float hit, HumanBodyBones limb, float reach) AnalyzeStrike(Animator animator, AnimationClip clip, bool legsOnly = false)
        {
            if (clip == null || !animator.isHuman || clip.length <= 0f)
                return (clip != null ? clip.length * 0.4f : 0.3f, HumanBodyBones.RightHand, 0.8f);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var limbs = StrikeLimbs.Select(animator.GetBoneTransform).ToArray();
            const int samples = 90;
            float dt = clip.length / samples;
            float scale = animator.transform.lossyScale.y;
            var start = new float[limbs.Length];
            float bestGain = -1f, bestT = clip.length * 0.4f, bestReach = 0.8f;
            HumanBodyBones bestLimb = HumanBodyBones.RightHand;
            var graph = PlayableGraph.Create("KryptonStrike");
            try
            {
                var output = AnimationPlayableOutput.Create(graph, "Strike", animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(playable);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                for (int i = 0; i <= samples; i++)
                {
                    playable.SetTime(i * dt);
                    graph.Evaluate();
                    Vector3 h = animator.transform.InverseTransformPoint(hips.position);
                    for (int k = 0; k < limbs.Length; k++)
                    {
                        if (limbs[k] == null || (legsOnly && k < 2)) continue;
                        Vector3 p = animator.transform.InverseTransformPoint(limbs[k].position) - h;
                        float reach = new Vector2(p.x, p.z).magnitude * scale;
                        if (i == 0) { start[k] = reach; continue; }
                        // Knees count less: a chambered leg is not yet the strike.
                        float gain = (reach - start[k]) * (k >= 4 ? 0.8f : 1f);
                        if (gain > bestGain)
                        {
                            bestGain = gain;
                            bestT = i * dt;
                            bestReach = reach;
                            bestLimb = StrikeLimbs[k];
                        }
                    }
                }
            }
            finally
            {
                graph.Destroy();
            }
            return (Mathf.Clamp(bestT, 0.06f, clip.length * 0.92f), bestLimb, bestReach);
        }

        static AvatarMask UpperBodyMask()
        {
            string path = MixamoDir + "/KryptonUpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, path);
            }
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head
                             || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                             || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers
                             || part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            EditorUtility.SetDirty(mask);
            return mask;
        }

        /// <summary>
        /// Base layer (IK pass): stride-matched Idle/Walk/Run blend in m/s, Jump, Dodge, Die.
        /// UpperBody layer (spine up): Attack / AttackHeavy / Hit, so strikes land while the legs keep running.
        /// </summary>
        static AnimatorController BuildAnimatorController(KryptonClipSet clips, KryptonLocomotionProfile profile)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            foreach (var p in new[] { "Speed", "LocoRate" })
                controller.AddParameter(p, AnimatorControllerParameterType.Float);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Combo", AnimatorControllerParameterType.Int);
            foreach (var p in new[] { "Attack", "AttackHeavy", "Dodge", "Hit", "Die" })
                controller.AddParameter(p, AnimatorControllerParameterType.Trigger);
            var rate = controller.parameters;
            foreach (var p in rate)
                if (p.name == "LocoRate") p.defaultFloat = 1f;
            controller.parameters = rate;

            var sm = controller.layers[0].stateMachine;

            var tree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            if (clips.Idle != null) tree.AddChild(clips.Idle, 0f);
            if (clips.Walk != null && clips.Walk != clips.Idle) tree.AddChild(clips.Walk, profile.walkClipSpeed);
            if (clips.Run != null && clips.Run != clips.Walk) tree.AddChild(clips.Run, profile.runClipSpeed);
            if (clips.Sprint != null && clips.Sprint != clips.Run && profile.sprintClipSpeed > profile.runClipSpeed)
                tree.AddChild(clips.Sprint, profile.sprintClipSpeed);

            var locoState = sm.AddState("Locomotion");
            locoState.motion = tree;
            locoState.speedParameter = "LocoRate";
            locoState.speedParameterActive = true;
            // Humanoid retargeting drifts planted feet unless the clip's own foot goals are kept.
            locoState.iKOnFeet = true;
            sm.defaultState = locoState;

            if (clips.Jump != null)
            {
                // Takeoff -> airborne loop -> landing when start/land clips exist, else a single Jump state.
                var jumpState = sm.AddState("Jump");
                jumpState.motion = clips.Jump;
                jumpState.iKOnFeet = true;
                var entry = jumpState;
                if (clips.JumpStart != null)
                {
                    entry = sm.AddState("JumpStart");
                    entry.motion = clips.JumpStart;
                    entry.speed = 1.3f;
                    var toAir = entry.AddTransition(jumpState);
                    toAir.hasExitTime = true;
                    toAir.exitTime = 0.8f;
                    toAir.duration = 0.1f;
                }
                var toJump = locoState.AddTransition(entry);
                toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
                toJump.hasExitTime = false;
                toJump.duration = 0.08f;

                var landTarget = locoState;
                if (clips.JumpLand != null)
                {
                    landTarget = sm.AddState("JumpLand");
                    landTarget.motion = clips.JumpLand;
                    landTarget.iKOnFeet = true;
                    landTarget.speed = 1.4f;
                    var settle = landTarget.AddTransition(locoState);
                    settle.hasExitTime = true;
                    settle.exitTime = 0.55f;
                    settle.duration = 0.15f;
                    // Running out of a landing blends straight back into locomotion.
                    var runOut = landTarget.AddTransition(locoState);
                    runOut.AddCondition(AnimatorConditionMode.Greater, profile.walkClipSpeed, "Speed");
                    runOut.hasExitTime = false;
                    runOut.duration = 0.2f;
                }
                foreach (var air in new[] { entry, jumpState }.Distinct())
                {
                    var land = air.AddTransition(landTarget);
                    land.AddCondition(AnimatorConditionMode.IfNot, 0f, "Jump");
                    land.hasExitTime = false;
                    land.duration = 0.08f;
                }
            }

            AnimatorState AddActionState(AnimatorStateMachine machine, AnimatorState back, string name,
                AnimationClip clip, string trigger, float playSpeed)
            {
                if (clip == null)
                    return null;
                var st = machine.AddState(name);
                st.motion = clip;
                st.speed = playSpeed;
                st.iKOnFeet = true;

                var enter = machine.AddAnyStateTransition(st);
                enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                enter.hasExitTime = false;
                enter.duration = 0.08f;
                enter.canTransitionToSelf = false;

                var exit = st.AddTransition(back);
                exit.hasExitTime = true;
                exit.exitTime = 0.85f;
                exit.duration = 0.15f;
                return st;
            }

            AddActionState(sm, locoState, "Dodge", clips.Dodge, "Dodge", 1.2f);
            var dieState = AddActionState(sm, locoState, "Die", clips.Die, "Die", 1f);
            if (dieState != null)
            {
                foreach (var t in dieState.transitions.ToArray())
                    dieState.RemoveTransition(t);
            }

            controller.AddLayer("UpperBody");
            var layers = controller.layers;
            layers[0].iKPass = true;
            layers[1].avatarMask = UpperBodyMask();
            layers[1].defaultWeight = 1f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            controller.layers = layers;

            var upper = controller.layers[1].stateMachine;
            var empty = upper.AddState("Empty");
            upper.defaultState = empty;
            for (int i = 0; i < clips.Combo.Length; i++)
            {
                if (AddActionState(upper, empty, "Attack" + (i + 1), clips.Combo[i], "Attack", 1.3f) == null)
                    continue;
                var enter = upper.anyStateTransitions.Last();
                if (clips.Combo.Length > 1)
                    enter.AddCondition(AnimatorConditionMode.Equals, i, "Combo");
                enter.canTransitionToSelf = true;
            }
            AddActionState(upper, empty, "AttackHeavy", clips.AttackHeavy, "AttackHeavy", 1.15f);
            AddActionState(upper, empty, "Hit", clips.Hit, "Hit", 1.2f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        static void NormalizeHeight(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return;

            // Prefer skinned mesh bounds (ignore stray props / huge import quirks).
            var skinned = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds bounds;
            if (skinned.Length > 0)
            {
                bounds = skinned[0].bounds;
                for (int i = 1; i < skinned.Length; i++)
                    bounds.Encapsulate(skinned[i].bounds);
            }
            else
            {
                bounds = renderers[0].bounds;
                foreach (var r in renderers)
                    bounds.Encapsulate(r.bounds);
            }

            float h = bounds.size.y;
            if (h < 0.2f || h > 50f)
            {
                Debug.LogWarning($"[MEGATRONUS] Suspicious model height {h:F2}m â€” leaving scale at 1.");
                return;
            }

            float k = HeightMeters / h;
            k = Mathf.Clamp(k, 0.05f, 8f);
            model.transform.localScale = Vector3.one * k;

            // Feet on ground: shift so bounds min.y sits at y=0 under root.
            float feet = bounds.min.y * k;
            if (Mathf.Abs(feet) > 0.001f)
                model.transform.localPosition = new Vector3(0f, -feet, 0f);
        }

        static void ApplyTechwear(GameObject model)
        {
            var techwear = MaterialLibrary.Get("Techwear");
            var accent = MaterialLibrary.Get("CyberAccent");
            if (techwear == null)
                return;

            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    // First submesh gets techwear, extras get the cyber accent trim.
                    mats[i] = (i == 0) ? techwear : (accent ?? techwear);
                }
                r.sharedMaterials = mats;
            }
        }

        // -------------------------------------------------- Zenitex-style full body

        /// <summary>
        /// Full ~1.8m military-cyber humanoid (Zenitex silhouette inspired).
        /// All limbs present â€” never a half-torso. Named parts feed AppearanceApplier.
        /// </summary>
        static GameObject BuildPrimitiveBody()
        {
            var root = new GameObject("Krypton");

            var skin = MaterialLibrary.Get("Skin");
            var olive = MaterialLibrary.Get("Techwear") ?? MaterialLibrary.Get("DarkPlastic");
            var metal = MaterialLibrary.Get("Metal") ?? olive;
            var cyber = MaterialLibrary.Get("CyberAccent");
            var hair = MaterialLibrary.Get("DarkPlastic");
            var pantsMat = MaterialLibrary.Get("DarkPlastic") ?? olive;

            AddPart(root, "Boot_L", PrimitiveType.Cube, new Vector3(-0.15f, 0.08f, 0.06f), new Vector3(0.2f, 0.14f, 0.32f), metal);
            AddPart(root, "Boot_R", PrimitiveType.Cube, new Vector3(0.15f, 0.08f, 0.06f), new Vector3(0.2f, 0.14f, 0.32f), metal);
            AddPart(root, "Pants_L", PrimitiveType.Capsule, new Vector3(-0.15f, 0.52f, 0f), new Vector3(0.24f, 0.44f, 0.24f), pantsMat);
            AddPart(root, "Pants_R", PrimitiveType.Capsule, new Vector3(0.15f, 0.52f, 0f), new Vector3(0.24f, 0.44f, 0.24f), pantsMat);
            AddPart(root, "Pants_Hip", PrimitiveType.Cube, new Vector3(0f, 0.92f, 0f), new Vector3(0.42f, 0.16f, 0.26f), pantsMat);

            AddPart(root, "Top_Torso", PrimitiveType.Cube, new Vector3(0f, 1.18f, 0f), new Vector3(0.46f, 0.52f, 0.28f), olive);
            AddPart(root, "Vest_Plate", PrimitiveType.Cube, new Vector3(0f, 1.22f, 0.14f), new Vector3(0.4f, 0.38f, 0.1f), metal);
            AddPart(root, "Vest_Trim", PrimitiveType.Cube, new Vector3(0f, 1.05f, 0.16f), new Vector3(0.36f, 0.06f, 0.04f), cyber);

            AddPart(root, "Arm_L", PrimitiveType.Capsule, new Vector3(-0.4f, 1.18f, 0f), new Vector3(0.14f, 0.36f, 0.14f), skin);
            AddPart(root, "Arm_R", PrimitiveType.Capsule, new Vector3(0.4f, 1.18f, 0f), new Vector3(0.14f, 0.36f, 0.14f), skin);
            AddPart(root, "Gauntlet_L", PrimitiveType.Cube, new Vector3(-0.4f, 0.86f, 0.04f), new Vector3(0.16f, 0.16f, 0.2f), metal);
            AddPart(root, "Gauntlet_R", PrimitiveType.Cube, new Vector3(0.4f, 0.86f, 0.04f), new Vector3(0.16f, 0.16f, 0.2f), metal);

            AddPart(root, "Shoulder_L", PrimitiveType.Cube, new Vector3(-0.36f, 1.4f, 0f), new Vector3(0.2f, 0.12f, 0.22f), metal);
            AddPart(root, "Shoulder_R", PrimitiveType.Cube, new Vector3(0.36f, 1.4f, 0f), new Vector3(0.2f, 0.12f, 0.22f), metal);

            AddPart(root, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.6f, 0.02f), new Vector3(0.26f, 0.3f, 0.26f), skin);
            AddPart(root, "Hair", PrimitiveType.Sphere, new Vector3(0f, 1.7f, -0.02f), new Vector3(0.28f, 0.14f, 0.28f), hair);
            AddPart(root, "Goggles", PrimitiveType.Cube, new Vector3(0f, 1.62f, 0.12f), new Vector3(0.22f, 0.06f, 0.06f), cyber);
            AddPart(root, "Backpack", PrimitiveType.Cube, new Vector3(0f, 1.2f, -0.2f), new Vector3(0.28f, 0.36f, 0.14f), olive);

            return root;
        }

        // ----------------------------------------------------------- shared

        static void AttachGameplay(GameObject root)
        {
            root.tag = "Player";

            var cc = root.GetComponent<CharacterController>();
            if (cc == null)
                cc = root.AddComponent<CharacterController>();
            cc.height = HeightMeters;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, HeightMeters * 0.5f, 0f);
            cc.skinWidth = 0.05f;
            cc.minMoveDistance = 0f;

            root.AddComponent<KryptonController>();
            root.AddComponent<KryptonCombat>();
            root.AddComponent<EstadoDeAco>();
            root.AddComponent<RupturaController>();
            root.AddComponent<PlayerHealth>();
            root.AddComponent<PowerVisualFx>();
            root.AddComponent<FitSwap>();
            root.AddComponent<KryptonAnimatorDriver>();
            root.AddComponent<KryptonRagdoll>();
            root.AddComponent<Cypher.CharacterSystem.AppearanceApplier>();
        }

        static void EnsurePrefabFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project"))
                    AssetDatabase.CreateFolder("Assets", "_Project");
                AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
            }
        }

        static void AddPart(GameObject root, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = scale;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            if (mat != null)
                part.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
#endif
