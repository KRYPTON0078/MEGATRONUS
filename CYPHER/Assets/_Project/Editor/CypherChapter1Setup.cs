#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Cypher.Core;
using Cypher.Companions;
using Cypher.Player;
using Cypher.Systems;
using Cypher.UI;

namespace Cypher.EditorTools
{
    /// <summary>
    /// One-click Chapter 1 build: URP pipeline (Ultra), PBR materials from CC0
    /// assets, modular-facade campus, lit scenes with reflection probes and
    /// bake-ready lightmap settings, cinematic intro and photo mode.
    /// Menu: MEGATRONUS -> Rebuild Playable Demo
    /// </summary>
    public static class CypherChapter1Setup
    {
        const string Root = "Assets/_Project";
        const string ScenesPath = Root + "/Scenes";
        const string SettingsPath = Root + "/Settings";
        const string PrefabsPath = Root + "/Prefabs";

        [MenuItem("MEGATRONUS/Open Playable Demo (Story Intro)", priority = 0)]
        public static void OpenPlayableDemo()
        {
            var path = ScenesPath + "/Intro_Story.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                EditorUtility.DisplayDialog("MEGATRONUS", "Intro_Story missing. Run MEGATRONUS -> Rebuild Playable Demo first.", "OK");
                return;
            }

            EditorSceneManager.OpenScene(path);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            Debug.Log("[MEGATRONUS] Opened Intro_Story and set as Play Mode start scene. Press Play.");
        }

        [MenuItem("MEGATRONUS/Start at RC Hub (skip intro)", priority = 2)]
        public static void StartAtHub()
        {
            var path = ScenesPath + "/RC_Hub.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                EditorUtility.DisplayDialog("MEGATRONUS", "RC_Hub missing. Run MEGATRONUS -> Rebuild Playable Demo first.", "OK");
                return;
            }

            EditorSceneManager.OpenScene(path);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            Debug.Log("[MEGATRONUS] Opened RC_Hub (intro skipped). Press Play.");
        }

        [MenuItem("MEGATRONUS/Rebuild Playable Demo", priority = 1)]
        public static void RebuildPlayableDemo()
        {
            SetupAllInternal(showDialog: true);
        }

        [MenuItem("MEGATRONUS/Setup All Chapter 1 Scenes")]
        public static void SetupAll()
        {
            SetupAllInternal(showDialog: true);
        }

        /// <summary>Batchmode entry: Unity.exe -executeMethod Cypher.EditorTools.CypherChapter1Setup.SetupAllBatch</summary>
        public static void SetupAllBatch()
        {
            SetupAllInternal(showDialog: false);
        }

        static void SetupAllInternal(bool showDialog)
        {
            EnsureFolders();
            EnsurePlayerTag();
            EnsureUrpPipeline();
            MaterialLibrary.EnsureAll();
            UmOsmCampusBuilder.BuildPrefab();
            var lighting = EnsureLightingSettings();

            KryptonHumanoidBuilder.BuildAndSavePrefab(PrefabsPath + "/Krypton.prefab", CreateLit);
            MonsterBuilder.BuildAll();
            var dayProfile = CreateOrLoadVolumeProfile(SettingsPath + "/DayVolume.asset", night: false);
            var nightProfile = CreateOrLoadVolumeProfile(SettingsPath + "/NightVolume.asset", night: true);

            CreateBootScene();
            CreateIntroScene(nightProfile, lighting);
            CreateHubScene(dayProfile, nightProfile, lighting);
            CreateCampusDayScene(lighting);
            CreateCampusNightScene(nightProfile, lighting);
            CreateBossScene(lighting);

            WriteBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var introPath = ScenesPath + "/Intro_Story.unity";
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(introPath);
            if (sceneAsset != null)
                EditorSceneManager.playModeStartScene = sceneAsset;

            if (!Application.isBatchMode)
                EditorSceneManager.OpenScene(introPath);

            Debug.Log("[MEGATRONUS] Chapter 1 Part 1 ready. Intro_Story is Play Mode start. Press Play.");

            if (showDialog && !Application.isBatchMode)
            {
                var cfg = CesiumCampusSetup.GetOrCreateConfig();
                string campusLine;
                if (CesiumWorldBuilder.ReadyToBuild())
                {
                    string mode = cfg.HasGoogleKey
                        ? "Google Map Tiles URL (video path)"
                        : "Cesium ion asset 2275207";
                    campusLine =
                        $"EXACT UM CAMPUS: ON\n" +
                        $"Origin: {CesiumWorldBuilder.UmLatitude:F5} N, {CesiumWorldBuilder.UmLongitude:F5} E\n" +
                        $"Tileset: {mode}\n" +
                        "Missions globe-anchored to N6 / Library E2 / FST E11.\n\n";
                }
                else
                {
                    campusLine =
                        "Real UM campus: OFF - procedural blockout in use.\n" +
                        "(MEGATRONUS > Set Cesium ion Token, or Set Google Maps API Key.)\n\n";
                }

                MegatronusNotify.Done(
                    "Chapter 1 - Part 1 rebuilt (Exact UM + Story V2).\n\n" + campusLine +
                    "Press Play for the full flow:\n" +
                    "1. Cold-open story intro over real Hengqin campus (ESC skips)\n" +
                    "2. Day mission at real N6 / Library / FST (+ Case File 037)\n" +
                    "3. NIGHT unlocks -> hunt waves -> GRUA-FERA boss\n" +
                    "4. Clue -> ZHANG XIAN unlocked -> her message -> end of Part 1\n\n" +
                    "P = Photo Mode, F12 = screenshot.");
            }
        }

        [MenuItem("MEGATRONUS/Open RC Hub Scene")]
        public static void OpenHub()
        {
            OpenPlayableDemo();
        }

        // -------------------------------------------------------- URP (Ultra)

        static void EnsureUrpPipeline()
        {
            var pipelinePath = SettingsPath + "/MEGATRONUS_URP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "MEGATRONUS_Renderer";
                AssetDatabase.CreateAsset(rendererData, SettingsPath + "/MEGATRONUS_Renderer.asset");

                TryAddSsao(rendererData);

                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "MEGATRONUS_URP";
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            // Ultra-tier settings
            pipeline.supportsHDR = true;
            pipeline.shadowDistance = 70f;
            pipeline.msaaSampleCount = 1; // URP only runs TAA with MSAA off; TAA also resolves dithered hair

            var so = new SerializedObject(pipeline);
            SetInt(so, "m_MainLightShadowmapResolution", 4096);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 2048);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 8);
            SetBool(so, "m_AdditionalLightShadowsSupported", true);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_ShadowCascadeCount", 4);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            QualitySettings.vSyncCount = 0;

            Debug.Log("[MEGATRONUS] URP pipeline assigned (Ultra tier: 4096 shadows, HDR, SSAO, TAA).");
        }

        static void TryAddSsao(UniversalRendererData rendererData)
        {
            try
            {
                var ssaoType = System.Type.GetType(
                    "UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
                if (ssaoType == null)
                {
                    Debug.LogWarning("[MEGATRONUS] SSAO renderer feature type not found; skipping.");
                    return;
                }

                var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ssaoType);
                feature.name = "SSAO";
                rendererData.rendererFeatures.Add(feature);
                AssetDatabase.AddObjectToAsset(feature, rendererData);
                rendererData.SetDirty();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[MEGATRONUS] Could not add SSAO feature: " + e.Message);
            }
        }

        static void SetInt(SerializedObject so, string prop, int value)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.intValue = value;
        }

        static void SetBool(SerializedObject so, string prop, bool value)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.boolValue = value;
        }

        // -------------------------------------------------- lighting settings

        static LightingSettings EnsureLightingSettings()
        {
            var path = SettingsPath + "/Ch1Lighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (ls != null)
                return ls;

            ls = new LightingSettings
            {
                name = "Ch1Lighting",
                bakedGI = true,
                realtimeGI = false,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                lightmapResolution = 12f,
                lightmapPadding = 2,
                lightmapMaxSize = 2048,
                directSampleCount = 32,
                indirectSampleCount = 256,
                environmentSampleCount = 256,
                ao = true,
                aoMaxDistance = 1.5f
            };
            AssetDatabase.CreateAsset(ls, path);
            return ls;
        }

        static void ApplySceneLighting(LightingSettings ls)
        {
            try { Lightmapping.lightingSettings = ls; }
            catch (System.Exception e) { Debug.LogWarning("[MEGATRONUS] Could not assign lighting settings: " + e.Message); }
        }

        static void ConfigureMainCamera()
        {
            var cam = Camera.main;
            if (cam == null)
                return;
            cam.allowHDR = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 6000f; // whole Hengqin campus + bay from street level
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.TemporalAntiAliasing;
                data.taaSettings.quality = TemporalAAQuality.High;
            }
        }

        static Light ConfigureSun(bool day)
        {
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .FirstOrDefault(l => l.type == LightType.Directional);
            if (sun == null)
            {
                var sunGo = new GameObject("Directional Light");
                sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
            }

            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sun.shadows = LightShadows.Soft;
            if (day)
            {
                sun.transform.rotation = Quaternion.Euler(50f, -32f, 0f);
                sun.intensity = 1.3f;
                sun.color = new Color(1f, 0.96f, 0.88f);
            }
            else
            {
                sun.transform.rotation = Quaternion.Euler(35f, 140f, 0f);
                sun.intensity = 0.08f;
                sun.color = new Color(0.55f, 0.65f, 1f);
            }
            RenderSettings.sun = sun;
            return sun;
        }

        static void AddReflectionProbe(string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
            probe.boxProjection = true;
            probe.size = size;
            probe.resolution = 256;
            probe.hdr = true;
        }

        // -------------------------------------------------------------- misc

        static void EnsureFolders()
        {
            EnsureFolder("Assets", "_Project");
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Settings");
            EnsureFolder(Root, "Prefabs");
            EnsureFolder(Root, "Art");
            EnsureFolder(Root, "Audio");
            EnsureFolder(Root, "Editor");
        }

        static void EnsureFolder(string parent, string name)
        {
            var path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, name);
        }

        static void EnsurePlayerTag()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                return;

            var so = new SerializedObject(assets[0]);
            var tags = so.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == "Player")
                    return;
            }

            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Player";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static VolumeProfile CreateOrLoadVolumeProfile(string assetPath, bool night)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(assetPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, assetPath);
            }

            void Ensure<T>(System.Action<T> configure) where T : VolumeComponent
            {
                if (!profile.TryGet(out T c))
                    c = profile.Add<T>(true);
                configure(c);
            }

            Ensure<Tonemapping>(t => t.mode.Override(TonemappingMode.ACES));
            Ensure<Bloom>(b =>
            {
                b.intensity.Override(night ? 1.5f : 0.2f);
                b.threshold.Override(night ? 0.8f : 1.1f);
                b.scatter.Override(night ? 0.78f : 0.7f);
                b.highQualityFiltering.Override(night);
            });
            Ensure<ColorAdjustments>(c =>
            {
                c.postExposure.Override(0f);
                c.contrast.Override(night ? 22f : 5f);
                c.saturation.Override(night ? 18f : 0f);
                // Mild cool cast only: a strong blue filter kills the magenta neon.
                c.colorFilter.Override(night
                    ? new Color(0.82f, 0.9f, 1.05f)
                    : new Color(1f, 0.97f, 0.9f));
            });
            Ensure<Vignette>(v => v.intensity.Override(night ? 0.38f : 0.15f));

            if (night)
            {
                // Teal shadows, magenta-warm highlights.
                Ensure<SplitToning>(s =>
                {
                    s.shadows.Override(new Color(0.1f, 0.55f, 0.6f));
                    s.highlights.Override(new Color(0.85f, 0.35f, 0.6f));
                    s.balance.Override(-15f);
                });
                Ensure<ChromaticAberration>(ch => ch.intensity.Override(0.14f));
                Ensure<FilmGrain>(g =>
                {
                    g.intensity.Override(0.22f);
                    g.type.Override(FilmGrainLookup.Medium1);
                });
            }

            EditorUtility.SetDirty(profile);
            return profile;
        }

        // -------------------------------------------------------------- scenes

        static void CreateBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boot = new GameObject("CypherBootstrap");
            boot.AddComponent<CypherBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenesPath + "/Boot.unity");
        }

        // Story V2 - cold open into the night fight, then the lore, the brother,
        // and Zhang Xian's interrupt. Beat 11 (index 10) is HER voice, not the narrator's.
        static readonly string[] IntroTexts =
        {
            // COLD OPEN - flash-forward into the night hunt.
            "Claws on wet stone. Fog with a heartbeat. Three a.m. on the Avenida da Universidade - and a first-year engineering student stands alone, staff burning teal, facing something the university insists does not exist.",
            "His grade average: excellent. His survival average: about to be tested. ...Freeze it there. To understand tonight, you need to go back. Seventy-two hours earlier.",
            // THE LORE.
            "Long before the neon, the Macau delta belonged to THEM. Titans of salt and shadow - terrorizing every ship, every shore, every soul. The survivors called it the Age of Hunger.",
            "Until the first engineers came. Mystics who drew mathematics like spells. They forged the SELO - a seal of iron verse and burning geometry, sunk beneath the Pearl River - and the titans went silent.",
            "Centuries passed. The legend faded into festival masks. And directly above the sleeping seal, humanity built... a university. Hengqin campus. Forty thousand students. None of them reading the warning under their feet.",
            "Because the Selo is old. Every night, when the last lab closes and the last light dies, it bleeds Essencia Espiritual - the raw current of the old world. And where Essencia flows... the monsters wake.",
            "The Rectorate knows. They have always known. Why do you think a modern university enforces a CURFEW?",
            // THE BROTHER - personal stakes.
            "Three years ago, during a curfew night, a fourth-year engineering student walked toward the lake... and never walked back. The Rectorate filed it in one line: 'voluntary withdrawal.' His dorm was scrubbed clean by morning.",
            "His name was DANIEL. And his little brother never believed a word of that file.",
            "That brother just enrolled in engineering. Not for the degree - for whatever the seal took from his family. His name is KRYPTON. Steel in his blood. A fracture in his soul.",
            // ZHANG XIAN INTERRUPT (female voice - not the narrator).
            "- You fight like him, you know. Same stance. Same anger. Daniel never stopped believing you would come. ...Pass your quiz, little engineer. The night is watching you back. -",
            // TITLE.
            "This is his campus. His hunt. His war. This... is MEGATRONUS.",
        };

        static void CreateIntroScene(VolumeProfile nightProfile, LightingSettings lighting)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ApplySceneLighting(lighting);
            UmCampusBuilder.ApplySkybox(day: false);
            UmOsmCampusBuilder.PlaceInScene(night: true);
            CesiumWorldBuilder.AddRealCampus(night: true);
            ConfigureSun(day: false);
            ConfigureMainCamera();

            var nightVolGo = new GameObject("NightVolume");
            var nightVol = nightVolGo.AddComponent<Volume>();
            nightVol.isGlobal = true;
            nightVol.profile = nightProfile;
            nightVol.weight = 1f;

            // Titan silhouettes looming beyond the fog.
            SpawnTitanSilhouette(new Vector3(-55f, 0f, 70f), 26f);
            SpawnTitanSilhouette(new Vector3(65f, 0f, 95f), 32f);
            SpawnTitanSilhouette(new Vector3(-20f, 0f, 130f), 40f);

            // The Selo: emissive glyph ring + light beam (south of campus axis).
            var sealRoot = new GameObject("Selo_Ring");
            sealRoot.transform.position = new Vector3(0f, 0.4f, -45f);
            var glyphMat = MaterialLibrary.Get("NeonTeal");
            for (int i = 0; i < 10; i++)
            {
                float ang = 36f * i;
                var glyph = GameObject.CreatePrimitive(PrimitiveType.Cube);
                glyph.name = "Glyph";
                glyph.transform.SetParent(sealRoot.transform, false);
                glyph.transform.localPosition = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * 8f;
                glyph.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                glyph.transform.localScale = new Vector3(1.6f, 2.4f, 0.25f);
                Object.DestroyImmediate(glyph.GetComponent<Collider>());
                if (glyphMat != null) glyph.GetComponent<Renderer>().sharedMaterial = glyphMat;
            }
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Selo_Beam";
            beam.transform.SetParent(sealRoot.transform, false);
            beam.transform.localPosition = new Vector3(0f, 15f, 0f);
            beam.transform.localScale = new Vector3(1.4f, 15f, 1.4f);
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            var beamMat = MaterialLibrary.Get("NeonMagenta");
            if (beamMat != null) beam.GetComponent<Renderer>().sharedMaterial = beamMat;

            TryAnchorLandmark(sealRoot, UmLandmark.Selo, 0.5);

            // The narrated sequence itself.
            var seq = new GameObject("IntroStorySequence").AddComponent<IntroStorySequence>();
            var introLines = Cypher.Story.StoryScript.Seq("intro");
            var introTexts = introLines.Length == 12 ? introLines.Select(l => l.text).ToArray() : IntroTexts;
            var clips = new AudioClip[introTexts.Length];
            for (int i = 0; i < clips.Length; i++)
                clips[i] = introLines.Length == 12
                    ? AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Resources/Voice/{introLines[i].id}.wav")
                    : AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/Narration/beat_{i + 1:00}.wav");

            var from = new[]
            {
                new Vector3(-90f, 28f, -70f), new Vector3(60f, 18f, -40f), new Vector3(0f, 10f, -75f),
                new Vector3(-18f, 6f, -60f), new Vector3(0f, 45f, -35f), new Vector3(-32f, 12f, -12f),
                new Vector3(10f, 5f, 8f), new Vector3(-9f, 4f, 26f), new Vector3(12f, 11f, -36f),
                new Vector3(0f, 3f, -42f), new Vector3(42f, 10f, -12f), new Vector3(0f, 14f, -18f)
            };
            var to = new[]
            {
                new Vector3(-58f, 22f, -48f), new Vector3(38f, 13f, -18f), new Vector3(0f, 8f, -56f),
                new Vector3(18f, 6f, -60f), new Vector3(0f, 30f, -2f), new Vector3(-14f, 9f, 6f),
                new Vector3(4f, 3f, 15f), new Vector3(9f, 4f, 26f), new Vector3(12f, 7f, -26f),
                new Vector3(0f, 2.6f, -26f), new Vector3(31f, 8f, 0f), new Vector3(0f, 38f, -58f)
            };
            var look = new[]
            {
                new Vector3(-55f, 16f, 70f), new Vector3(0f, 5f, 20f), new Vector3(0f, 2f, -45f),
                new Vector3(0f, 1.5f, -45f), new Vector3(0f, 6f, 42f), new Vector3(0f, 9f, 42f),
                new Vector3(0f, 3f, 20f), new Vector3(0f, 3f, 20f), new Vector3(12f, 5f, -18f),
                new Vector3(0f, 2f, -8f), new Vector3(26f, 6f, 5f), new Vector3(0f, 9f, 30f)
            };

            // Real campus: fly the dolly higher so it sweeps over the streamed UM rooftops.
            if (CesiumWorldBuilder.ReadyToBuild())
            {
                for (int i = 0; i < from.Length; i++)
                {
                    from[i] += Vector3.up * 22f;
                    to[i] += Vector3.up * 22f;
                }
            }

            seq.SetBeats(introTexts, clips, from, to, look);

            // Start the camera at the first waypoint so frame 1 is composed.
            if (Camera.main != null)
            {
                Camera.main.transform.position = from[0];
                Camera.main.transform.rotation = Quaternion.LookRotation((look[0] - from[0]).normalized);
            }

            EditorSceneManager.SaveScene(scene, ScenesPath + "/Intro_Story.unity");
        }

        static void SpawnTitanSilhouette(Vector3 pos, float height)
        {
            var root = new GameObject("Titan_Silhouette");
            root.transform.position = pos;

            var dark = MaterialLibrary.Get("DarkPlastic");
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            body.transform.localScale = new Vector3(height * 0.35f, height * 0.5f, height * 0.35f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            if (dark != null) body.GetComponent<Renderer>().sharedMaterial = dark;

            var glow = MaterialLibrary.Get("NeonMagenta");
            foreach (float dx in new[] { -0.06f, 0.06f })
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = "Eye";
                eye.transform.SetParent(root.transform, false);
                eye.transform.localPosition = new Vector3(dx * height, height * 0.82f, -height * 0.14f);
                eye.transform.localScale = Vector3.one * height * 0.035f;
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                if (glow != null) eye.GetComponent<Renderer>().sharedMaterial = glow;
            }
        }

        static void CreateHubScene(VolumeProfile dayProfile, VolumeProfile nightProfile, LightingSettings lighting)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ApplySceneLighting(lighting);

            var systems = new GameObject("Systems");
            systems.AddComponent<CypherBootstrap>();
            systems.AddComponent<ResidentialCollegeHub>();
            systems.AddComponent<RuntimeHubUI>();
            systems.AddComponent<AppearanceCreatorUI>();
            systems.AddComponent<ReturnToHubHotkey>();
            systems.AddComponent<PhotoMode>();

            var dayNight = systems.AddComponent<DayNightController>();
            var sun = ConfigureSun(day: false);

            var dayVolGo = new GameObject("DayVolume");
            var dayVol = dayVolGo.AddComponent<Volume>();
            dayVol.isGlobal = true;
            dayVol.priority = 0;
            dayVol.profile = dayProfile;
            dayVol.weight = 1f;

            var nightVolGo = new GameObject("NightVolume");
            var nightVol = nightVolGo.AddComponent<Volume>();
            nightVol.isGlobal = true;
            nightVol.priority = 1;
            nightVol.profile = nightProfile;
            nightVol.weight = 1f;

            var so = new SerializedObject(dayNight);
            so.FindProperty("sunLight").objectReferenceValue = sun;
            so.FindProperty("dayVolume").objectReferenceValue = dayVol;
            so.FindProperty("nightVolume").objectReferenceValue = nightVol;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Hub interior at origin + night campus as backdrop for the intro.
            UmCampusBuilder.BuildHubInterior();
            UmCampusBuilder.Build(day: false);
            var campusGeo = GameObject.Find("Campus_Night_Geo");
            if (campusGeo != null)
                campusGeo.transform.position = new Vector3(0f, 0f, 75f);

            SpawnKrypton(new Vector3(0f, 0.15f, -3f));
            ConfigureMainCamera();
            AddReflectionProbe("Probe_Hub", new Vector3(0f, 3f, 0f), new Vector3(26f, 8f, 20f));
            AddReflectionProbe("Probe_NeonPlaza", new Vector3(0f, 3f, 95f), new Vector3(24f, 10f, 24f));

            // 20-second cinematic dolly: neon plaza -> library -> FST -> behind Krypton.
            var introGo = new GameObject("CinematicIntro");
            var intro = introGo.AddComponent<CinematicIntro>();
            intro.SetPath(
                new[]
                {
                    new Vector3(0f, 22f, 118f),
                    new Vector3(0f, 7f, 96f),
                    new Vector3(-11f, 9f, 102f),
                    new Vector3(13f, 11f, 89f),
                    new Vector3(6f, 5f, 25f),
                    new Vector3(0f, 2.4f, -7.5f)
                },
                new[]
                {
                    new Vector3(0f, 5f, 95f),
                    new Vector3(0f, 5f, 95f),
                    new Vector3(0f, 9f, 117f),
                    new Vector3(26f, 6f, 80f),
                    new Vector3(0f, 1.7f, -3f),
                    new Vector3(0f, 1.5f, -3f)
                },
                20f);

            EditorSceneManager.SaveScene(scene, ScenesPath + "/RC_Hub.unity");
        }

        static void CreateCampusDayScene(LightingSettings lighting)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ApplySceneLighting(lighting);
            UmCampusBuilder.ApplySkybox(day: true);
            UmOsmCampusBuilder.PlaceInScene(night: false);
            CesiumWorldBuilder.AddRealCampus(night: false);
            ConfigureSun(day: true);

            var systems = new GameObject("Systems");
            systems.AddComponent<CypherBootstrap>();
            systems.AddComponent<ExamManager>();
            systems.AddComponent<QuizUI>();
            systems.AddComponent<JoyTextBeat>();
            systems.AddComponent<ReturnToHubHotkey>();
            systems.AddComponent<PhotoMode>();
            systems.AddComponent<ForceDayOnLoad>();

            // Chapter 1: N6 registry office → Library Moodle quiz (markers snap at runtime).
            AddMissionTrigger("Trigger_Enroll_N6", MissionTriggerKind.Enroll,
                ResolveMarker("Ch1_RegistryDeskMarker", new Vector3(55f, 1.5f, 575f)),
                new Vector3(6f, 3f, 5f));
            AddMissionTrigger("Trigger_Quiz_FST", MissionTriggerKind.Quiz,
                ResolveMarker("Ch2_StudyRoomMarker", new Vector3(80f, 1.5f, 179.5f)),
                new Vector3(5f, 3f, 4f));

            // Chapter 2: loan desk + study room sit inside the E2 west lobby (LibraryEntrance markers).
            AddMissionTrigger("Ch2_Trigger_LibraryDesk", MissionTriggerKind.Enroll,
                ResolveMarker("Ch2_LibraryDeskMarker", new Vector3(76f, 1.5f, 176f)),
                new Vector3(5f, 3f, 4f), chapter: 2);
            AddMissionTrigger("Ch2_Trigger_StudyRoom", MissionTriggerKind.Quiz,
                ResolveMarker("Ch2_StudyRoomMarker", new Vector3(80f, 1.5f, 179.5f)),
                new Vector3(5f, 3f, 4f), chapter: 2);

            // Daniel's redacted case file near N6.
            var caseFile = CaseFilePickup.Spawn(new Vector3(17f, 0f, -22f));
            TryAnchorLandmark(caseFile.gameObject, UmLandmark.CaseFileN6, 1.0);

            SpawnKrypton(new Vector3(0f, 0.15f, -20f), UmLandmark.SpawnDay);
            ConfigureMainCamera();
            AddReflectionProbe("Probe_Fountain", new Vector3(0f, 2f, 8f), new Vector3(20f, 8f, 20f));

            EditorSceneManager.SaveScene(scene, ScenesPath + "/Campus_Day.unity");
        }

        static void CreateCampusNightScene(VolumeProfile nightProfile, LightingSettings lighting)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ApplySceneLighting(lighting);
            UmCampusBuilder.ApplySkybox(day: false);
            UmOsmCampusBuilder.PlaceInScene(night: true);
            CesiumWorldBuilder.AddRealCampus(night: true);
            ConfigureSun(day: false);

            var systems = new GameObject("Systems");
            systems.AddComponent<CypherBootstrap>();
            systems.AddComponent<ForceNightOnLoad>();
            systems.AddComponent<ReturnToHubHotkey>();
            systems.AddComponent<PhotoMode>();
            systems.AddComponent<NightHuntDirector>();
            systems.AddComponent<NightVibe>();

            var nightVolGo = new GameObject("NightVolume");
            var nightVol = nightVolGo.AddComponent<Volume>();
            nightVol.isGlobal = true;
            nightVol.profile = nightProfile;
            nightVol.weight = 1f;

            SpawnKrypton(new Vector3(0f, 0.15f, 0f), UmLandmark.SpawnNight);
            ConfigureMainCamera();
            // Static guards removed - NightHuntDirector spawns the waves with the rise effect.

            AddReflectionProbe("Probe_NeonPlaza", new Vector3(0f, 3f, 20f), new Vector3(24f, 10f, 24f));
            AddReflectionProbe("Probe_FSTSpine", new Vector3(14f, 3f, 12f), new Vector3(22f, 8f, 12f));

            // The Chapter 1 night is the plaza hunt; the old Grua cube, extract pad and boss door
            // would teleport the player out mid-story.
            var plaza = new GameObject("NeonPlazaMarker");
            plaza.transform.position = new Vector3(0f, 0.1f, 20f);
            plaza.AddComponent<NeonPlazaMarker>();
            plaza.AddComponent<NightDressing>();
            TryAnchorLandmark(plaza, UmLandmark.Plaza, 0.2);

            // Chapter 2 night: the open lawn east of the Library (NightHuntDirector moves the fight here).
            var lawn = new GameObject("Ch2_LibraryLawn");
            lawn.transform.position = new Vector3(232f, 0.1f, 173f);
            TryAnchorLandmark(lawn, UmLandmark.Selo, 0.2);
            AddReflectionProbe("Probe_LibraryLawn", lawn.transform.position + Vector3.up * 3f, new Vector3(30f, 10f, 30f));

            new GameObject("NightRain").AddComponent<NightRain>();

            EditorSceneManager.SaveScene(scene, ScenesPath + "/Campus_Night.unity");
        }

        static void CreateBossScene(LightingSettings lighting)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ApplySceneLighting(lighting);
            UmCampusBuilder.ApplySkybox(day: false);
            ConfigureSun(day: false);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "LabFloor";
            floor.transform.localScale = new Vector3(5f, 1f, 5f);
            floor.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get("Concrete");

            var wallMat = MaterialLibrary.Get("Concrete");
            CreateBox("LabWall_N", new Vector3(0f, 4f, 18f), new Vector3(30f, 8f, 0.5f), wallMat);
            CreateBox("LabWall_S", new Vector3(0f, 4f, -18f), new Vector3(30f, 8f, 0.5f), wallMat);
            CreateBox("LabWall_E", new Vector3(15f, 4f, 0f), new Vector3(0.5f, 8f, 36f), wallMat);
            CreateBox("LabWall_W", new Vector3(-15f, 4f, 0f), new Vector3(0.5f, 8f, 36f), wallMat);
            CreateBox("Lab_NeonRing", new Vector3(0f, 7.5f, 0f), new Vector3(20f, 0.2f, 0.2f), MaterialLibrary.Get("NeonMagenta"));

            var arena = GameObject.Find("LabFloor");
            if (arena != null)
                UmCampusBuilder.MarkStaticRecursive(arena);

            var systems = new GameObject("Systems");
            systems.AddComponent<CypherBootstrap>();
            systems.AddComponent<ReturnToHubHotkey>();
            systems.AddComponent<PhotoMode>();

            SpawnKrypton(new Vector3(0f, 0.15f, -10f));
            ConfigureMainCamera();
            SpawnJoy(new Vector3(2f, 0.1f, -9f));

            var berma = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            berma.name = "BERMA";
            berma.transform.position = new Vector3(0f, 4f, 8f);
            berma.transform.localScale = new Vector3(6f, 4f, 6f);
            berma.AddComponent<BermaBoss>();
            berma.AddComponent<BermaAttackPulse>();
            berma.GetComponent<Renderer>().sharedMaterial = CreateLit(new Color(0.3f, 0.3f, 0.35f), true, new Color(1f, 0.4f, 0.1f) * 2.5f, 0.7f);

            var extract = GameObject.CreatePrimitive(PrimitiveType.Cube);
            extract.name = "ExtractZone_RC";
            extract.transform.position = new Vector3(0f, 0.5f, -14f);
            extract.transform.localScale = new Vector3(5f, 1f, 3f);
            Object.DestroyImmediate(extract.GetComponent<Collider>());
            var col = extract.AddComponent<BoxCollider>();
            col.isTrigger = true;
            extract.AddComponent<ExtractZone>();
            extract.GetComponent<Renderer>().sharedMaterial = CreateLit(new Color(0.1f, 1f, 0.5f), true, new Color(0.2f, 1f, 0.4f) * 2f, 0.7f);

            EditorSceneManager.SaveScene(scene, ScenesPath + "/FST_Lab_Boss.unity");
        }

        static Vector3 ResolveMarker(string name, Vector3 fallback)
        {
            var go = GameObject.Find(name);
            return go != null ? go.transform.position : fallback;
        }

        static void AddMissionTrigger(string name, MissionTriggerKind kind, Vector3 pos, Vector3 size,
            UmLandmark? landmark = null, int chapter = 1)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            var trig = go.AddComponent<MissionTrigger>();
            trig.SetKind(kind);
            trig.SetChapter(chapter);
            if (landmark.HasValue)
                TryAnchorLandmark(go, landmark.Value, 1.5);
        }

        static void TryAnchorLandmark(GameObject go, UmLandmark landmark, double heightMeters,
            bool keepAnchor = true)
        {
            if (!CesiumWorldBuilder.ReadyToBuild() || go == null) return;
            CesiumWorldBuilder.AnchorLandmark(go, landmark, heightMeters, keepAnchor);
        }

        static void CreateBox(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            UmCampusBuilder.MarkStaticRecursive(go);
        }

        static Material CreateLit(Color color, bool emit, Color? emitColor, float smooth)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                         ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", smooth > 0.8f ? 0.8f : 0f);
            if (emit)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", emitColor ?? color * 2f);
            }

            return mat;
        }

        static GameObject SpawnKrypton(Vector3 pos, UmLandmark? landmark = null)
        {
            var instance = KryptonHumanoidBuilder.SpawnFromPrefabOrBuild(pos, CreateLit);
            // Place once at the real landmark, then drop the GlobeAnchor so CharacterController can move freely.
            if (landmark.HasValue)
                TryAnchorLandmark(instance, landmark.Value, 0.15, keepAnchor: false);
            return instance;
        }

        static void SpawnJoy(Vector3 pos)
        {
            var joy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            joy.name = "ZhangXian";
            joy.transform.position = pos + Vector3.up * 0.9f;
            joy.transform.localScale = new Vector3(0.85f, 0.9f, 0.85f);
            joy.AddComponent<JoyCompanion>();
            joy.GetComponent<Renderer>().sharedMaterial = CreateLit(new Color(0.75f, 0.55f, 0.9f), true, new Color(0.8f, 0.4f, 1f) * 1.5f, 0.6f);
        }

        static void SpawnTerracotta(Vector3 pos)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            g.name = "TerracottaGuard";
            g.transform.position = pos + Vector3.up * 1f;
            g.AddComponent<TerracottaGuard>();
            g.AddComponent<TerracottaAI>();
            g.GetComponent<Renderer>().sharedMaterial = CreateLit(new Color(0.75f, 0.42f, 0.28f), true, new Color(1f, 0.4f, 0.1f) * 1.2f, 0.4f);
        }

        static void WriteBuildSettings()
        {
            var scenes = new[]
            {
                ScenesPath + "/Intro_Story.unity",
                ScenesPath + "/Campus_Day.unity",
                ScenesPath + "/RC_Hub.unity",
                ScenesPath + "/Campus_Night.unity",
                ScenesPath + "/FST_Lab_Boss.unity",
                ScenesPath + "/Boot.unity"
            };

            EditorBuildSettings.scenes = scenes
                .Where(p => AssetDatabase.LoadAssetAtPath<SceneAsset>(p) != null || File.Exists(p))
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();
        }
    }
}
#endif
