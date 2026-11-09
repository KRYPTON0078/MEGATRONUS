#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Cypher.Combat;
using Cypher.Player;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Builds the night creatures (Resources/Monsters/*.prefab) from the Mixamo characters in
    /// Art/Characters/Monsters: Humanoid import, an Animator per archetype (locomotion blend + named
    /// attack / reaction states, clips shared across bodies through Humanoid retargeting), attack impact
    /// frames measured from the clips, emissive material copies for the seal glow, ragdoll and brain.
    /// </summary>
    public static class MonsterBuilder
    {
        const string ArtDir = "Assets/_Project/Art/Characters/Monsters";
        const string OutDir = "Assets/_Project/Resources/Monsters";

        class Attack
        {
            public string clip;
            public float damage;
            public HitKind kind;
            public float range = 2f, cooldown = 2.5f, aoeRadius = 3f, minRange;
            public bool aoe, leap, unblockable, projectile;
            public int minPhase = 1, projectiles = 1;
            public float weight = 1f;
        }

        class Spec
        {
            public string name, display, skin;
            public MonsterArchetype arch;
            public float height, hp, run, walk, engage, radius, stagger = 140f;
            public Color glow;
            public bool shield, tome;
            public string idle, walkClip, runClip, roar, hit, hitBig, knockdown, getup, death;
            public Attack[] attacks;
        }

        static Spec[] Specs() => new[]
        {
            new Spec
            {
                name = "Swarmer", display = "HOLLOWED", skin = "Parasite/Parasite_idle", arch = MonsterArchetype.Swarmer,
                height = 1.8f, hp = 55f, run = 5.6f, walk = 1.2f, engage = 3.2f, radius = 0.4f, glow = new Color(0.85f, 0.2f, 1f),
                idle = "Parasite_idle", walkClip = "Parasite_walk", runClip = "Parasite_run", roar = "Parasite_scream",
                hit = "Parasite_hit", hitBig = "Parasite_hit_back", knockdown = "Parasite_death_fwd", getup = "Parasite_getup", death = "Parasite_death",
                attacks = new[]
                {
                    new Attack { clip = "Parasite_attack", damage = 10f, kind = HitKind.Light, range = 1.7f, cooldown = 2.2f },
                    new Attack { clip = "Parasite_swipe", damage = 13f, kind = HitKind.Heavy, range = 1.9f, cooldown = 3f },
                },
            },
            new Spec
            {
                name = "SwarmerB", display = "HOLLOWED", skin = "Zombiegirl/Zombiegirl_idle", arch = MonsterArchetype.Swarmer,
                height = 1.72f, hp = 45f, run = 6.1f, walk = 1.3f, engage = 3f, radius = 0.38f, glow = new Color(0.2f, 1f, 0.9f),
                idle = "Zombiegirl_idle", walkClip = "Parasite_walk", runClip = "Parasite_run", roar = "Parasite_scream",
                hit = "Parasite_hit", hitBig = "Parasite_hit_back", knockdown = "Parasite_death_fwd", getup = "Parasite_getup", death = "Parasite_death",
                attacks = new[]
                {
                    new Attack { clip = "Parasite_swipe", damage = 11f, kind = HitKind.Light, range = 1.8f, cooldown = 2f },
                    new Attack { clip = "Parasite_attack", damage = 10f, kind = HitKind.Light, range = 1.7f, cooldown = 2.4f },
                },
            },
            new Spec
            {
                name = "Brute", display = "HOLLOWED BRUTE", skin = "Warrok/Warrok_idle", arch = MonsterArchetype.Brute,
                height = 2.35f, hp = 170f, run = 4.6f, walk = 1.4f, engage = 3.8f, radius = 0.65f, glow = new Color(1f, 0.45f, 0.1f),
                idle = "Mutant_idle", walkClip = "Mutant_walk", runClip = "Mutant_run", roar = "Mutant_roar",
                hit = "Parasite_hit_head", hitBig = "Parasite_hit_back", knockdown = "Parasite_death_fwd", getup = "Parasite_getup", death = "Mutant_death",
                attacks = new[]
                {
                    new Attack { clip = "Mutant_swipe", damage = 20f, kind = HitKind.Heavy, range = 2.4f, cooldown = 3f },
                    new Attack { clip = "Mutant_punch", damage = 16f, kind = HitKind.Heavy, range = 2.2f, cooldown = 2.5f },
                    new Attack { clip = "Mutant_overhead", damage = 28f, kind = HitKind.Knockdown, range = 2.6f, cooldown = 6f, aoe = true, aoeRadius = 3.2f, unblockable = true, weight = 0.6f },
                },
            },
            new Spec
            {
                name = "Leaper", display = "MAW", skin = "Maw/Maw_idle", arch = MonsterArchetype.Leaper,
                height = 1.95f, hp = 75f, run = 6.4f, walk = 1.2f, engage = 4f, radius = 0.5f, glow = new Color(0.2f, 1f, 0.55f),
                idle = "Maw_idle", walkClip = "Parasite_walk", runClip = "Maw_run", roar = "Maw_scream",
                hit = "Parasite_hit", hitBig = "Parasite_hit_back", knockdown = "Parasite_death_fwd", getup = "Parasite_getup", death = "Maw_death",
                attacks = new[]
                {
                    new Attack { clip = "Maw_leap", damage = 18f, kind = HitKind.Knockdown, leap = true, minRange = 4.5f, range = 11f, aoeRadius = 2.6f, cooldown = 5f },
                    new Attack { clip = "Parasite_swipe", damage = 12f, kind = HitKind.Heavy, range = 1.9f, cooldown = 2.5f },
                },
            },
            new Spec
            {
                name = "Warden", display = "GRUA-FERA  //  WARDEN OF THE SELO", skin = "Mutant/Mutant_idle", arch = MonsterArchetype.Warden,
                height = 3.4f, hp = 900f, run = 4.2f, walk = 1.6f, engage = 4.6f, radius = 1f, stagger = 150f, glow = new Color(1f, 0.3f, 0.9f),
                idle = "Mutant_idle", walkClip = "Mutant_walk", runClip = "Mutant_run", roar = "Mutant_roar",
                hit = "Parasite_hit_head", hitBig = "Parasite_hit_back", knockdown = null, getup = null, death = "Mutant_death",
                attacks = new[]
                {
                    new Attack { clip = "Mutant_swipe", damage = 22f, kind = HitKind.Heavy, range = 3.4f, cooldown = 2.6f },
                    new Attack { clip = "Mutant_punch", damage = 18f, kind = HitKind.Heavy, range = 3.2f, cooldown = 2.2f },
                    new Attack { clip = "Mutant_overhead", damage = 32f, kind = HitKind.Knockdown, range = 3.6f, cooldown = 5.5f, aoe = true, aoeRadius = 4.2f, unblockable = true },
                    new Attack { clip = "Mutant_jump_attack", damage = 30f, kind = HitKind.Knockdown, leap = true, minRange = 6f, range = 16f, aoeRadius = 4f, unblockable = true, cooldown = 7f, minPhase = 2 },
                    new Attack { clip = "Mutant_flex", damage = 0f, kind = HitKind.Light, range = 0f, cooldown = 14f, minPhase = 3, weight = 0.3f },
                },
            },
            // Chapter 2: the Library.
            new Spec
            {
                name = "Proctor", display = "BOUND PROCTOR", skin = "Warrok/Warrok_idle", arch = MonsterArchetype.Shield, shield = true,
                height = 2.15f, hp = 130f, run = 4.3f, walk = 1.3f, engage = 3.3f, radius = 0.6f, glow = new Color(1f, 0.78f, 0.3f),
                idle = "Mutant_idle", walkClip = "Mutant_walk", runClip = "Mutant_run", roar = "Mutant_roar",
                hit = "Parasite_hit_head", hitBig = "Parasite_hit_back", knockdown = "Parasite_death_fwd", getup = "Parasite_getup", death = "Mutant_death",
                attacks = new[]
                {
                    new Attack { clip = "Mutant_punch", damage = 15f, kind = HitKind.Heavy, range = 2.2f, cooldown = 2.6f },
                    new Attack { clip = "Mutant_swipe", damage = 19f, kind = HitKind.Heavy, range = 2.4f, cooldown = 3.4f },
                },
            },
            new Spec
            {
                name = "Archivist", display = "ARCHIVIST", skin = "Parasite/Parasite_idle", arch = MonsterArchetype.Ranged, tome = true,
                height = 1.9f, hp = 60f, run = 5f, walk = 2.4f, engage = 9f, radius = 0.42f, glow = new Color(1f, 0.6f, 0.2f),
                idle = "Parasite_idle", walkClip = "Parasite_walk", runClip = "Parasite_run", roar = "Parasite_scream",
                hit = "Parasite_hit", hitBig = "Parasite_hit_back", knockdown = "Parasite_death_fwd", getup = "Parasite_getup", death = "Parasite_death",
                attacks = new[]
                {
                    new Attack { clip = "Parasite_attack", damage = 9f, projectile = true, minRange = 3.5f, range = 17f, cooldown = 3.2f },
                    new Attack { clip = "Parasite_swipe", damage = 9f, kind = HitKind.Light, range = 1.8f, cooldown = 2.4f, weight = 0.5f },
                },
            },
            new Spec
            {
                name = "Curator", display = "THE CURATOR", skin = "Warrok/Warrok_idle", arch = MonsterArchetype.Curator, shield = true,
                height = 3.3f, hp = 1150f, run = 4.4f, walk = 1.7f, engage = 4.6f, radius = 1f, stagger = 170f, glow = new Color(1f, 0.75f, 0.25f),
                idle = "Mutant_idle", walkClip = "Mutant_walk", runClip = "Mutant_run", roar = "Mutant_roar",
                hit = "Parasite_hit_head", hitBig = "Parasite_hit_back", knockdown = null, getup = null, death = "Mutant_death",
                attacks = new[]
                {
                    new Attack { clip = "Mutant_swipe", damage = 22f, kind = HitKind.Heavy, range = 3.4f, cooldown = 2.5f },
                    new Attack { clip = "Mutant_punch", damage = 18f, kind = HitKind.Heavy, range = 3.2f, cooldown = 2.2f },
                    new Attack { clip = "Mutant_overhead", damage = 32f, kind = HitKind.Knockdown, range = 3.6f, cooldown = 5.5f, aoe = true, aoeRadius = 4.2f, unblockable = true },
                    new Attack { clip = "Mutant_roar", damage = 12f, projectile = true, projectiles = 3, minRange = 5f, range = 20f, cooldown = 5f, minPhase = 2, weight = 1.4f },
                    new Attack { clip = "Mutant_jump_attack", damage = 30f, kind = HitKind.Knockdown, leap = true, minRange = 6f, range = 16f, aoeRadius = 4f, unblockable = true, cooldown = 6.5f, minPhase = 3 },
                },
            },
        };

        [MenuItem("MEGATRONUS/Rebuild Monsters")]
        public static void RebuildMenu()
        {
            int n = BuildAll();
            MegatronusNotify.Done(n > 0 ? $"Built {n} night creatures into {OutDir}." : "No Mixamo monster FBX found in " + ArtDir);
        }

        public static int BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(ArtDir)) return 0;
            EnsureFolder(OutDir);
            EnsureFolder(OutDir + "/Materials");

            var skins = new HashSet<string>(Specs().Select(s => s.skin));
            foreach (var path in Directory.GetFiles(ArtDir, "*.fbx", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')))
            {
                string rel = path.Substring(ArtDir.Length + 1).Replace(".fbx", "");
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                var borrowed = imp != null && imp.avatarSetup == ModelImporterAvatarSetup.CopyFromOther ? imp.sourceAvatar : null;
                KryptonHumanoidBuilder.ConfigureHumanoid(path, borrowed, keepMaterials: skins.Contains(rel));
            }

            foreach (var skin in skins)
                ExtractSkinTextures($"{ArtDir}/{skin}.fbx");

            int built = 0;
            foreach (var spec in Specs())
            {
                try
                {
                    if (Build(spec)) built++;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[MEGATRONUS] Monster {spec.name} failed: {e}");
                }
            }
            AssetDatabase.SaveAssets();
            return built;
        }

        static AnimationClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string folder = name.Split('_')[0];
            string path = $"{ArtDir}/{folder}/{name}.fbx";
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
        }

        /// <summary>
        /// Auto-mapping can fail on the skinned export while the same rig's skinless clips map fine;
        /// reuse a sibling clip's humanoid avatar (identical Mixamo bone names).
        /// </summary>
        static bool BorrowAvatar(string skinPath)
        {
            var imp = AssetImporter.GetAtPath(skinPath) as ModelImporter;
            if (imp == null) return false;
            string dir = Path.GetDirectoryName(skinPath).Replace('\\', '/');
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { dir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (p == skinPath) continue;
                var src = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault(a => a.isHuman && a.isValid);
                if (src == null) continue;
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = src;
                imp.SaveAndReimport();
                Debug.Log($"[MEGATRONUS] {Path.GetFileName(skinPath)}: humanoid avatar borrowed from {Path.GetFileName(p)}");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Mixamo skins embed their textures in the FBX; the imported materials stay white until they
        /// are extracted next to the model, after which the reimport binds them.
        /// </summary>
        static void ExtractSkinTextures(string skinPath)
        {
            var imp = AssetImporter.GetAtPath(skinPath) as ModelImporter;
            if (imp == null) return;
            // One skin per character folder; "Textures" beside the model is where Unity's search looks.
            string texDir = Path.GetDirectoryName(skinPath).Replace('\\', '/') + "/Textures";
            if (AssetDatabase.IsValidFolder(texDir) && AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }).Length > 0) return;
            EnsureFolder(texDir);
            if (!imp.ExtractTextures(texDir))
            {
                Debug.LogWarning($"[MEGATRONUS] {Path.GetFileName(skinPath)}: no embedded textures to extract");
                return;
            }
            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                string lower = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                if (lower.Contains("normal"))
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
            }
            imp.materialSearch = ModelImporterMaterialSearch.Local;
            imp.SaveAndReimport();
            Debug.Log($"[MEGATRONUS] {Path.GetFileName(skinPath)}: textures extracted to {texDir}");
        }

        /// <summary>The skin's own avatar, or the one it copies (CopyFromOther stores none in the file).</summary>
        static Avatar SkinAvatar(string skinPath)
        {
            var own = AssetDatabase.LoadAllAssetsAtPath(skinPath).OfType<Avatar>().FirstOrDefault();
            if (own != null) return own;
            var imp = AssetImporter.GetAtPath(skinPath) as ModelImporter;
            return imp != null && imp.avatarSetup == ModelImporterAvatarSetup.CopyFromOther ? imp.sourceAvatar : null;
        }

        static bool Build(Spec s)
        {
            string skinPath = $"{ArtDir}/{s.skin}.fbx";
            var skinAsset = AssetDatabase.LoadAssetAtPath<GameObject>(skinPath);
            var avatar = SkinAvatar(skinPath);
            if (skinAsset != null && (avatar == null || !avatar.isHuman) && BorrowAvatar(skinPath))
                avatar = SkinAvatar(skinPath);
            if (skinAsset == null || avatar == null || !avatar.isHuman)
            {
                Debug.LogWarning($"[MEGATRONUS] Monster {s.name}: no humanoid skin at {skinPath}");
                return false;
            }

            var root = new GameObject("Monster_" + s.name);
            try
            {
                var model = (GameObject)Object.Instantiate(skinAsset);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                Normalize(model, s.height);
                KryptonHumanoidBuilder.EnsureUrpLitOnRenderers(model);
                EmissiveCopies(model, s.name);

                if (!model.TryGetComponent<Animator>(out var anim)) anim = model.AddComponent<Animator>();
                anim.avatar = avatar;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                var brain = root.AddComponent<MonsterBrain>();
                var attacks = new List<MonsterAttack>();
                foreach (var a in s.attacks)
                {
                    var clip = Clip(a.clip);
                    if (clip == null) continue;
                    float hit = a.projectile ? clip.length * 0.45f
                        : a.leap || a.aoe ? AnalyzeLanding(anim, clip) : KryptonHumanoidBuilder.AnalyzeStrike(anim, clip).hit;
                    attacks.Add(new MonsterAttack
                    {
                        state = "atk_" + a.clip.Substring(a.clip.IndexOf('_') + 1),
                        damage = a.damage, kind = a.kind, range = a.range, hitTime = hit, length = clip.length,
                        cooldown = a.cooldown, aoe = a.aoe, aoeRadius = a.aoeRadius, leap = a.leap, minRange = a.minRange,
                        unblockable = a.unblockable, minPhase = a.minPhase, weight = a.weight,
                        projectile = a.projectile, projectiles = a.projectiles,
                    });
                }

                anim.runtimeAnimatorController = BuildController(s, attacks);

                brain.archetype = s.arch;
                brain.displayName = s.display;
                brain.maxHp = s.hp;
                brain.runSpeed = s.run;
                brain.walkSpeed = s.walk;
                brain.engageRadius = s.engage;
                brain.radius = s.radius;
                brain.staggerThreshold = s.stagger;
                brain.glow = s.glow;
                brain.shielded = s.shield;
                brain.attacks = attacks.ToArray();
                brain.hitLength = Len(s.hit, 0.6f);
                brain.hitBigLength = Len(s.hitBig, 1f);
                brain.knockdownLength = Len(s.knockdown, 1.6f);
                brain.getupLength = Len(s.getup, 2f);
                brain.roarLength = Len(s.roar, 2.5f);
                brain.hasGetup = Clip(s.getup) != null;
                brain.hasWalk = Clip(s.walkClip) != null;

                var cc = root.GetComponent<CharacterController>();
                cc.height = s.height;
                cc.radius = s.radius;
                cc.center = new Vector3(0f, s.height * 0.5f, 0f);
                cc.slopeLimit = 55f;
                cc.stepOffset = Mathf.Min(0.45f, s.height * 0.2f);
                cc.skinWidth = 0.05f;
                cc.minMoveDistance = 0f;

                var rag = root.AddComponent<KryptonRagdoll>();
                var so = new SerializedObject(rag);
                so.FindProperty("totalMass").floatValue = 70f * Mathf.Pow(s.height / 1.8f, 3f);
                so.ApplyModifiedPropertiesWithoutUndo();

                AddSealGlow(anim, s);
                if (s.shield) AddDoorShield(anim, s);
                if (s.tome) AddTome(anim, s);

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{OutDir}/{s.name}.prefab");
                Debug.Log($"[MEGATRONUS] Monster {s.name}: {attacks.Count} attacks ({string.Join(", ", attacks.Select(a => $"{a.state}@{a.hitTime:F2}/{a.length:F2}s"))})");
                return prefab != null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static float Len(string clip, float fallback)
        {
            var c = Clip(clip);
            return c != null ? c.length : fallback;
        }

        static AnimatorController BuildController(Spec s, List<MonsterAttack> attacks)
        {
            string path = $"{OutDir}/{s.name}.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = controller.layers[0].stateMachine;

            var tree = new BlendTree { name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(Clip(s.idle), 0f);
            var walk = Clip(s.walkClip);
            if (walk != null) tree.AddChild(walk, s.walk);
            var run = Clip(s.runClip);
            if (run != null) tree.AddChild(run, s.run);
            var loco = sm.AddState("Locomotion");
            loco.motion = tree;
            loco.iKOnFeet = true;
            sm.defaultState = loco;

            void Action(string state, AnimationClip clip, bool hold = false)
            {
                if (clip == null) return;
                var st = sm.AddState(state);
                st.motion = clip;
                st.iKOnFeet = true;
                if (hold) return;
                var exit = st.AddTransition(loco);
                exit.hasExitTime = true;
                exit.exitTime = 0.95f;
                exit.duration = 0.2f;
            }

            Action("roar", Clip(s.roar));
            Action("hit", Clip(s.hit));
            Action("hit_big", Clip(s.hitBig));
            Action("knockdown", Clip(s.knockdown) ?? Clip(s.hitBig), hold: Clip(s.knockdown) != null);
            Action("getup", Clip(s.getup));
            Action("death", Clip(s.death), hold: true);
            foreach (var a in s.attacks)
            {
                var st = "atk_" + a.clip.Substring(a.clip.IndexOf('_') + 1);
                if (sm.states.All(x => x.state.name != st)) Action(st, Clip(a.clip));
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>Landing frame of a jump / slam: hips back down after their highest point (or the hands' lowest).</summary>
        static float AnalyzeLanding(Animator animator, AnimationClip clip)
        {
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null || clip.length <= 0f) return clip.length * 0.55f;
            const int samples = 90;
            float dt = clip.length / samples;
            var y = new float[samples + 1];
            var hand = new float[samples + 1];
            var lh = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var rh = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var graph = PlayableGraph.Create("MonsterLanding");
            try
            {
                var output = AnimationPlayableOutput.Create(graph, "Landing", animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(playable);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                for (int i = 0; i <= samples; i++)
                {
                    playable.SetTime(i * dt);
                    graph.Evaluate();
                    y[i] = animator.transform.InverseTransformPoint(hips.position).y;
                    hand[i] = Mathf.Min(
                        lh != null ? animator.transform.InverseTransformPoint(lh.position).y : 9f,
                        rh != null ? animator.transform.InverseTransformPoint(rh.position).y : 9f);
                }
            }
            finally
            {
                graph.Destroy();
            }
            int peak = 0;
            for (int i = 1; i <= samples; i++) if (y[i] > y[peak]) peak = i;
            float rise = y[peak] - y[0];
            if (rise > 0.15f * Mathf.Abs(y[0]) && peak < samples)
            {
                for (int i = peak; i <= samples; i++)
                    if (y[i] <= y[0] + rise * 0.15f) return Mathf.Clamp(i * dt, 0.2f, clip.length * 0.9f);
            }
            // Ground slam: the moment the fists are lowest after the wind-up.
            int low = samples / 5;
            for (int i = samples / 5; i <= samples * 4 / 5; i++) if (hand[i] < hand[low]) low = i;
            return Mathf.Clamp(low * dt, 0.2f, clip.length * 0.9f);
        }

        static void Normalize(GameObject model, float height)
        {
            var skinned = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (skinned.Length == 0) return;
            var b = skinned[0].bounds;
            foreach (var r in skinned) b.Encapsulate(r.bounds);
            if (b.size.y < 0.05f) return;
            float k = height / b.size.y;
            model.transform.localScale = Vector3.one * k;
            model.transform.localPosition = new Vector3(0f, -b.min.y * k, 0f);
        }

        /// <summary>Per-monster material copies with emission enabled so the brain can pulse the seal glow.</summary>
        static void EmissiveCopies(GameObject model, string name)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    string path = $"{OutDir}/Materials/{name}_{Sanitize(src.name)}.mat";
                    var dst = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (dst == null)
                    {
                        dst = new Material(src);
                        AssetDatabase.CreateAsset(dst, path);
                    }
                    else
                    {
                        dst.CopyPropertiesFromMaterial(src);
                        dst.shader = src.shader;
                    }
                    dst.EnableKeyword("_EMISSION");
                    dst.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    if (dst.HasProperty("_EmissionColor")) dst.SetColor("_EmissionColor", Color.black);
                    if (dst.HasProperty("_Smoothness")) dst.SetFloat("_Smoothness", Mathf.Max(dst.GetFloat("_Smoothness"), 0.45f));
                    EditorUtility.SetDirty(dst);
                    mats[i] = dst;
                }
                r.sharedMaterials = mats;
            }
        }

        static string Sanitize(string n) => string.Concat(n.Select(c => char.IsLetterOrDigit(c) ? c : '_'));

        static void AddSealGlow(Animator anim, Spec s)
        {
            var head = anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Head) ?? anim.transform;
            var go = new GameObject("SealGlow");
            go.transform.SetParent(head, false);
            go.transform.position = head.position + anim.transform.forward * (0.55f * s.height / 1.8f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = s.glow;
            l.range = 2.6f * s.height / 1.8f;
            l.intensity = 1.6f;
            l.shadows = LightShadows.None;
        }

        /// <summary>A library door carried as a slab in front of the chest, with the seal's script glowing on it.</summary>
        static void AddDoorShield(Animator anim, Spec s)
        {
            var chest = anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.transform;
            float k = s.height / 2.15f;
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "DoorShield";
            Object.DestroyImmediate(door.GetComponent<Collider>());
            door.transform.SetParent(chest, false);
            door.transform.position = chest.position + anim.transform.forward * (0.5f * k) + Vector3.down * (0.25f * k);
            door.transform.rotation = anim.transform.rotation;
            door.transform.localScale = Vector3.one;
            var world = new Vector3(1.0f * k, 1.7f * k, 0.09f * k);
            var ls = chest.lossyScale;
            door.transform.localScale = new Vector3(world.x / ls.x, world.y / ls.y, world.z / ls.z);
            door.GetComponent<Renderer>().sharedMaterial = PropMaterial("DoorShield", new Color(0.24f, 0.14f, 0.07f), s.glow * 0.6f);
        }

        /// <summary>The Archivist's open tome in the right hand: the source of its burning pages.</summary>
        static void AddTome(Animator anim, Spec s)
        {
            var hand = anim.GetBoneTransform(HumanBodyBones.RightHand) ?? anim.transform;
            var tome = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tome.name = "Tome";
            Object.DestroyImmediate(tome.GetComponent<Collider>());
            tome.transform.SetParent(hand, false);
            tome.transform.position = hand.position + anim.transform.forward * 0.08f;
            tome.transform.rotation = anim.transform.rotation;
            var world = new Vector3(0.28f, 0.06f, 0.36f);
            var ls = hand.lossyScale;
            tome.transform.localScale = new Vector3(world.x / ls.x, world.y / ls.y, world.z / ls.z);
            tome.GetComponent<Renderer>().sharedMaterial = PropMaterial("Tome", new Color(0.35f, 0.08f, 0.05f), s.glow * 1.8f);
            var l = tome.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = s.glow;
            l.range = 2.2f;
            l.intensity = 1.4f;
            l.shadows = LightShadows.None;
        }

        static Material PropMaterial(string name, Color baseColor, Color emission)
        {
            string path = $"{OutDir}/Materials/Prop_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
