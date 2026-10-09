#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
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
                    ? "Krypton rebuilt from Quaternius/Mixamo humanoid (Idle/Walk/Punch + Animator).\nWASD turns you; camera follows.\nRun Rebuild Playable Demo."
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

            // Character body + Anims/** — never pick _Retired junk.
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

            // A MetaHuman skeleton differs from the Mixamo/Quaternius rigs: clips keep their own avatars
            // and retarget through Humanoid instead of copying the character's avatar.
            bool metaHuman = KryptonMetaHumanSetup.IsMetaHuman(charPath);
            foreach (var p in fbxPaths.Where(p => p != charPath))
                ConfigureHumanoid(p, metaHuman ? null : charAvatar, keepMaterials: false);

            var controller = BuildAnimatorController(fbxPaths, charPath);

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
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Debug.Log("[MEGATRONUS] Krypton built from Quaternius/Mixamo humanoid: " + Path.GetFileName(charPath));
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

        static void EnsureUrpLitOnRenderers(GameObject model)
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

        static Avatar ConfigureHumanoid(string fbxPath, Avatar sourceAvatar, bool keepMaterials)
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

            // Loop locomotion clips by take/clip name (Quaternius multi-take FBX).
            var clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                foreach (var c in clips)
                {
                    var cn = (c.name ?? "").ToLowerInvariant();
                    bool shouldLoop = cn.Contains("idle") || cn.Contains("walk") || cn.Contains("run")
                                      || cn.Contains("sprint") || cn.Contains("jog") || cn.Contains("fast");
                    c.loopTime = shouldLoop;
                }
                importer.clipAnimations = clips;
                dirty = true;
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

        static AnimatorController BuildAnimatorController(List<string> fbxPaths, string charPath)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackHeavy", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dodge", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var sm = controller.layers[0].stateMachine;

            AnimationClip Find(params string[] keys)
            {
                // Prefer matching AnimationClip name inside any FBX (Quaternius multi-take).
                foreach (var p in fbxPaths)
                {
                    foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                    {
                        if (clip.name.StartsWith("__preview")) continue;
                        var n = clip.name.ToLowerInvariant();
                        if (keys.Any(k => n.Contains(k)))
                            return clip;
                    }
                }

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
                    var guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { JammoAnimDir });
                    foreach (var g in guids)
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

            AnimationClip AnyFromCharacter()
            {
                return AssetDatabase.LoadAllAssetsAtPath(charPath).OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.StartsWith("__preview"));
            }

            var idle = Find("idle") ?? Find("standing") ?? AnyFromCharacter();
            var walk = Find("walk") ?? idle;
            // Quaternius pack often has Walk but no Run — reuse Walk for jog/sprint thresholds.
            var run = Find("run") ?? Find("jog") ?? walk;
            var sprint = Find("sprint", "fast") ?? run;
            var jump = Find("jump") ?? Find("fall") ?? Find("land");
            var attack = Find("punch") ?? Find("attack") ?? Find("hit");
            var attackHeavy = Find("punch2") ?? Find("hook") ?? attack;
            var dodge = Find("dodge") ?? Find("roll") ?? Find("receivehit") ?? Find("recievehit") ?? attack;
            var die = Find("dying", "death", "die");

            // Locomotion blend tree: idle -> walk -> run -> sprint
            var tree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            if (idle != null) tree.AddChild(idle, 0f);
            if (walk != null) tree.AddChild(walk, 0.25f);
            if (run != null) tree.AddChild(run, 0.6f);
            if (sprint != null) tree.AddChild(sprint, 1f);
            // If only Idle+Walk exist, still fill higher thresholds with Walk so sprint looks faster.
            if (walk != null && run == walk)
            {
                // already added; animator Speed param scales feel via driver
            }

            var locoState = sm.AddState("Locomotion");
            locoState.motion = tree;
            sm.defaultState = locoState;

            if (jump != null)
            {
                var jumpState = sm.AddState("Jump");
                jumpState.motion = jump;
                var toJump = locoState.AddTransition(jumpState);
                toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
                toJump.hasExitTime = false;
                toJump.duration = 0.08f;
                var fromJump = jumpState.AddTransition(locoState);
                fromJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "Jump");
                fromJump.hasExitTime = false;
                fromJump.duration = 0.12f;
            }

            AnimatorState AddActionState(string name, AnimationClip clip, string trigger, float exitSpeed = 1.1f)
            {
                if (clip == null)
                    return null;
                var st = sm.AddState(name);
                st.motion = clip;
                st.speed = exitSpeed;

                var enter = sm.AddAnyStateTransition(st);
                enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                enter.hasExitTime = false;
                enter.duration = 0.08f;
                enter.canTransitionToSelf = false;

                var exit = st.AddTransition(locoState);
                exit.hasExitTime = true;
                exit.exitTime = 0.85f;
                exit.duration = 0.15f;
                return st;
            }

            AddActionState("Attack", attack, "Attack", 1.3f);
            AddActionState("AttackHeavy", attackHeavy, "AttackHeavy", 1.15f);
            AddActionState("Dodge", dodge, "Dodge", 1.2f);
            var dieState = AddActionState("Die", die, "Die", 1f);
            if (dieState != null)
            {
                foreach (var t in dieState.transitions.ToArray())
                    dieState.RemoveTransition(t);
            }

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
                Debug.LogWarning($"[MEGATRONUS] Suspicious model height {h:F2}m — leaving scale at 1.");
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
        /// All limbs present — never a half-torso. Named parts feed AppearanceApplier.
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
