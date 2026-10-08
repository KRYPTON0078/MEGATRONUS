#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Cypher.EditorTools
{
    /// <summary>
    /// UM-inspired Hengqin campus with modular PBR facades:
    /// base slab + floor bands + inset window strips + roof lip + canopy,
    /// streetlights, benches, planters, PBR ground, day/night skyboxes.
    /// All static geometry is flagged for lightmap baking.
    /// </summary>
    public static class UmCampusBuilder
    {
        static Material M(string key) => MaterialLibrary.Get(key);

        public static void Build(bool day)
        {
            var sceneRoot = new GameObject(day ? "Campus_Day_Geo" : "Campus_Night_Geo");

            // Two layers so CampusWorldSwitch can hide the blockout buildings/ground
            // when the real Cesium campus streams in, while keeping neon/lights/benches.
            var root = new GameObject("Structures");           // hidden in Real Campus mode
            root.transform.SetParent(sceneRoot.transform, false);
            var dressing = new GameObject("Dressing");         // always visible
            dressing.transform.SetParent(sceneRoot.transform, false);

            // ------------------------------------------------------- ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "CampusGround";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(14f, 1f, 14f);
            ground.GetComponent<Renderer>().sharedMaterial = day ? M("Asphalt") : M("AsphaltWet");

            // Central axis walkway (UM-style long spine)
            Box(root, "CentralAxis_Walkway", new Vector3(0f, 0.04f, 10f), new Vector3(10f, 0.08f, 80f), M("Pavers"));
            Box(root, "CrossWalkway", new Vector3(0f, 0.04f, 12f), new Vector3(60f, 0.07f, 6f), M("Pavers"));

            // ------------------------------------------------- buildings
            // Residential College cluster (west)
            Facade(root, "RC_Moon_Chun", new Vector3(-28f, 0f, -5f), new Vector2(14f, 10f), 4, "Brick", day);
            Facade(root, "RC_Choi_Kai_Yau", new Vector3(-28f, 0f, 10f), new Vector2(12f, 10f), 3, "Brick", day);
            Box(root, "RC_Hub_Courtyard", new Vector3(-18f, 0.02f, 2f), new Vector3(8f, 0.05f, 12f), M("Foliage"));

            // Library mass (north-central)
            Facade(root, "Biblioteca_Central", new Vector3(0f, 0f, 42f), new Vector2(22f, 14f), 5, "Concrete", day);
            Box(root, "Library_Steps", new Vector3(0f, 0.5f, 32f), new Vector3(12f, 1f, 4f), M("Concrete"));

            // FST engineering spine / labs (east)
            Facade(root, "FST_E11", new Vector3(26f, 0f, 5f), new Vector2(16f, 12f), 4, "Concrete", day);
            Facade(root, "FST_Lab_Annex", new Vector3(26f, 0f, 22f), new Vector2(14f, 10f), 3, "Concrete", day);
            Box(root, "FST_Spine_Plaza", new Vector3(14f, 0.05f, 12f), new Vector3(18f, 0.1f, 8f), M("Pavers"));

            // FAH / admin silhouettes
            Facade(root, "FAH_E21", new Vector3(-10f, 0f, 28f), new Vector2(10f, 8f), 3, "Brick", day);
            Facade(root, "Admin_N6", new Vector3(12f, 0f, -18f), new Vector2(14f, 10f), 2, "Concrete", day);

            // ------------------------------------------------- dressing
            for (int i = 0; i < 8; i++)
                Tree(dressing, new Vector3(-10f + i * 3f, 0f, -8f));
            for (int i = 0; i < 5; i++)
            {
                Bench(dressing, new Vector3(-4f, 0f, -2f + i * 10f), 90f);
                Bench(dressing, new Vector3(4f, 0f, 2f + i * 10f), -90f);
                Planter(dressing, new Vector3(-6.5f, 0f, i * 12f));
                Planter(dressing, new Vector3(6.5f, 0f, 4f + i * 12f));
            }

            // Streetlights along the central axis (real lights budgeted at night)
            for (int i = 0; i < 6; i++)
            {
                Streetlight(dressing, new Vector3(-5.6f, 0f, -14f + i * 13f), night: !day, withLight: !day && i % 2 == 0);
                Streetlight(dressing, new Vector3(5.6f, 0f, -8f + i * 13f), night: !day, withLight: !day && i % 2 == 1);
            }

            if (!day)
            {
                // Neon night plaza in front of library
                Box(dressing, "NeonPlaza_Wet", new Vector3(0f, 0.06f, 20f), new Vector3(16f, 0.05f, 16f), M("AsphaltWet"));
                Box(dressing, "NeonArch_L", new Vector3(-6f, 3f, 20f), new Vector3(0.4f, 6f, 0.4f), M("NeonTeal"));
                Box(dressing, "NeonArch_R", new Vector3(6f, 3f, 20f), new Vector3(0.4f, 6f, 0.4f), M("NeonMagenta"));
                Box(dressing, "NeonArch_Top", new Vector3(0f, 6.2f, 20f), new Vector3(12.4f, 0.4f, 0.4f), M("NeonTeal"));
                Box(dressing, "NeonSign_UM", new Vector3(0f, 5f, 28f), new Vector3(10f, 1.2f, 0.3f), M("NeonTeal"));
                Box(dressing, "HoloGlyph_1", new Vector3(-12f, 2f, 15f), new Vector3(2f, 3f, 0.15f), M("NeonMagenta"));
                Box(dressing, "HoloGlyph_2", new Vector3(12f, 2.5f, 18f), new Vector3(2f, 4f, 0.15f), M("NeonTeal"));

                PointLight(dressing, "PlazaLight_Teal", new Vector3(-5f, 4.5f, 20f), new Color(0.2f, 0.95f, 1f), 14f, 2.2f);
                PointLight(dressing, "PlazaLight_Magenta", new Vector3(5f, 4.5f, 20f), new Color(1f, 0.3f, 0.85f), 14f, 2.2f);
                PointLight(dressing, "SignLight", new Vector3(0f, 5f, 26.5f), new Color(0.3f, 1f, 1f), 10f, 1.6f);
            }
            else
            {
                Box(root, "Day_Fountain_Ring", new Vector3(0f, 0.3f, 8f), new Vector3(6f, 0.4f, 6f), M("Glass"));
            }

            MarkStaticRecursive(sceneRoot);
            ApplySkybox(day);
        }

        public static void BuildHubInterior()
        {
            var root = new GameObject("RC_Hub_Geo");

            Box(root, "RC_Floor", new Vector3(0f, 0f, 0f), new Vector3(24f, 0.2f, 18f), M("Wood"));
            Box(root, "RC_Wall_Back", new Vector3(0f, 3f, 9f), new Vector3(24f, 6f, 0.4f), M("Brick"));
            Box(root, "RC_Wall_L", new Vector3(-12f, 3f, 0f), new Vector3(0.4f, 6f, 18f), M("Brick"));
            Box(root, "RC_Wall_R", new Vector3(12f, 3f, 0f), new Vector3(0.4f, 6f, 18f), M("Brick"));
            Box(root, "RC_Ceiling", new Vector3(0f, 6f, 0f), new Vector3(24f, 0.2f, 18f), M("Concrete"));
            Box(root, "RC_Desk", new Vector3(0f, 0.6f, 4f), new Vector3(4f, 1.2f, 1.5f), M("Wood"));
            Box(root, "RC_DeskTop", new Vector3(0f, 1.25f, 4f), new Vector3(4.2f, 0.1f, 1.7f), M("Metal"));
            Box(root, "RC_Neon_Strip", new Vector3(0f, 4.5f, 8.7f), new Vector3(10f, 0.2f, 0.2f), M("NeonTeal"));
            Box(root, "RC_Neon_Strip_L", new Vector3(-11.7f, 4.5f, 0f), new Vector3(0.2f, 0.2f, 12f), M("NeonMagenta"));
            Box(root, "GarageBay_Marker", new Vector3(6f, 0.05f, -4f), new Vector3(5f, 0.1f, 4f), M("NeonTeal"));

            // Lounge dressing
            Box(root, "Sofa_Seat", new Vector3(-6f, 0.35f, -4f), new Vector3(3f, 0.5f, 1.2f), M("Techwear"));
            Box(root, "Sofa_Back", new Vector3(-6f, 0.85f, -4.5f), new Vector3(3f, 0.7f, 0.25f), M("Techwear"));
            Box(root, "CoffeeTable", new Vector3(-6f, 0.3f, -2.2f), new Vector3(1.4f, 0.4f, 0.8f), M("DarkPlastic"));

            PointLight(root, "HubWarmLight", new Vector3(0f, 4f, 2f), new Color(1f, 0.85f, 0.6f), 12f, 1.6f);
            PointLight(root, "HubNeonFill", new Vector3(0f, 4.2f, 8f), new Color(0.3f, 0.95f, 1f), 8f, 1.2f);

            MarkStaticRecursive(root);
            ApplySkybox(day: false);
        }

        // ----------------------------------------------------------- facade

        /// <summary>
        /// Modular facade: base slab + repeated floor bands with inset window
        /// strips + roof lip + entrance canopy. Depth offsets catch light.
        /// </summary>
        static void Facade(GameObject parent, string name, Vector3 pos, Vector2 footprint, int floors, string shellKey, bool day)
        {
            const float baseH = 0.8f;
            const float bandH = 0.9f;
            const float winH = 2.1f;
            float floorH = bandH + winH;

            var root = new GameObject(name);
            root.transform.SetParent(parent.transform, false);
            root.transform.position = pos;

            var shell = M(shellKey);
            var windowMat = day ? M("CurtainWall") : M("WindowsNight");

            // Structural core (collider for the whole building)
            float totalH = baseH + floors * floorH + 0.35f;
            var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            core.name = "Core";
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = new Vector3(0f, totalH * 0.5f, 0f);
            core.transform.localScale = new Vector3(footprint.x - 0.3f, totalH, footprint.y - 0.3f);
            core.GetComponent<Renderer>().sharedMaterial = shell;

            // Base slab
            Child(root, "BaseSlab", new Vector3(0f, baseH * 0.5f, 0f),
                new Vector3(footprint.x + 0.5f, baseH, footprint.y + 0.5f), M("Concrete"));

            float y = baseH;
            for (int f = 0; f < floors; f++)
            {
                // Window strip (inset)
                Child(root, $"Windows_{f}", new Vector3(0f, y + winH * 0.5f, 0f),
                    new Vector3(footprint.x - 0.15f, winH, footprint.y - 0.15f), windowMat, collider: false);
                y += winH;

                // Concrete band (protrudes so edges catch light)
                Child(root, $"Band_{f}", new Vector3(0f, y + bandH * 0.5f, 0f),
                    new Vector3(footprint.x + 0.35f, bandH, footprint.y + 0.35f), shell, collider: false);
                y += bandH;
            }

            // Roof lip
            Child(root, "RoofLip", new Vector3(0f, y + 0.175f, 0f),
                new Vector3(footprint.x + 0.6f, 0.35f, footprint.y + 0.6f), M("Metal"), collider: false);

            // Entrance canopy (front = -Z toward axis)
            Child(root, "Canopy", new Vector3(0f, 3.1f, -footprint.y * 0.5f - 1.2f),
                new Vector3(5f, 0.25f, 2.6f), M("Metal"), collider: false);
            Child(root, "Canopy_Post_L", new Vector3(-2.2f, 1.5f, -footprint.y * 0.5f - 2.2f),
                new Vector3(0.18f, 3f, 0.18f), M("Metal"), collider: false);
            Child(root, "Canopy_Post_R", new Vector3(2.2f, 1.5f, -footprint.y * 0.5f - 2.2f),
                new Vector3(0.18f, 3f, 0.18f), M("Metal"), collider: false);
            Child(root, "Entrance_Glass", new Vector3(0f, 1.6f, -footprint.y * 0.5f - 0.05f),
                new Vector3(4.2f, 3f, 0.12f), M("Glass"), collider: false);

            // Night accent strip on the roofline
            if (!day)
                Child(root, "RoofNeon", new Vector3(0f, y + 0.45f, -footprint.y * 0.5f - 0.1f),
                    new Vector3(footprint.x * 0.9f, 0.15f, 0.15f), M("NeonTeal"), collider: false);
        }

        // --------------------------------------------------------- dressing

        static void Streetlight(GameObject parent, Vector3 pos, bool night, bool withLight)
        {
            var root = new GameObject("Streetlight");
            root.transform.SetParent(parent.transform, false);
            root.transform.position = pos;

            Child(root, "Pole", new Vector3(0f, 2.2f, 0f), new Vector3(0.12f, 4.4f, 0.12f), M("Metal"), collider: false);
            Child(root, "Arm", new Vector3(0.45f, 4.35f, 0f), new Vector3(1f, 0.08f, 0.08f), M("Metal"), collider: false);
            Child(root, "Head", new Vector3(0.9f, 4.28f, 0f), new Vector3(0.4f, 0.12f, 0.18f),
                night ? M("NeonTeal") : M("DarkPlastic"), collider: false);

            if (withLight)
                PointLight(root, "StreetLamp", new Vector3(0.9f, 4.1f, 0f), new Color(0.75f, 0.9f, 1f), 9f, 1.4f);
        }

        static void Bench(GameObject parent, Vector3 pos, float yaw)
        {
            var root = new GameObject("Bench");
            root.transform.SetParent(parent.transform, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Child(root, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.08f, 0.5f), M("Wood"), collider: false);
            Child(root, "Leg_L", new Vector3(-0.7f, 0.22f, 0f), new Vector3(0.08f, 0.45f, 0.45f), M("Metal"), collider: false);
            Child(root, "Leg_R", new Vector3(0.7f, 0.22f, 0f), new Vector3(0.08f, 0.45f, 0.45f), M("Metal"), collider: false);
        }

        static void Planter(GameObject parent, Vector3 pos)
        {
            var root = new GameObject("Planter");
            root.transform.SetParent(parent.transform, false);
            root.transform.position = pos;
            Child(root, "Pot", new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.6f, 1f), M("Concrete"), collider: false);
            Child(root, "Bush", new Vector3(0f, 0.85f, 0f), new Vector3(0.9f, 0.6f, 0.9f), M("Foliage"), collider: false,
                type: PrimitiveType.Sphere);
        }

        static void Tree(GameObject parent, Vector3 pos)
        {
            var root = new GameObject("Tree");
            root.transform.SetParent(parent.transform, false);
            root.transform.position = pos;
            Child(root, "Trunk", new Vector3(0f, 1.1f, 0f), new Vector3(0.25f, 2.2f, 0.25f), M("Wood"), collider: false,
                type: PrimitiveType.Cylinder);
            Child(root, "Foliage_1", new Vector3(0f, 2.6f, 0f), new Vector3(1.8f, 1.6f, 1.8f), M("Foliage"), collider: false,
                type: PrimitiveType.Sphere);
            Child(root, "Foliage_2", new Vector3(0.4f, 3.1f, 0.3f), new Vector3(1.2f, 1.1f, 1.2f), M("Foliage"), collider: false,
                type: PrimitiveType.Sphere);
        }

        // ----------------------------------------------------------- helpers

        static void PointLight(GameObject parent, string name, Vector3 localPos, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Mixed;
        }

        static void Child(GameObject parent, string name, Vector3 localPos, Vector3 scale, Material mat,
            bool collider = true, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!collider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void Box(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        public static void MarkStaticRecursive(GameObject root)
        {
            var flags = StaticEditorFlags.ContributeGI
                        | StaticEditorFlags.ReflectionProbeStatic
                        | StaticEditorFlags.BatchingStatic
                        | StaticEditorFlags.OccludeeStatic
                        | StaticEditorFlags.OccluderStatic;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }

        public static void ApplySkybox(bool day)
        {
            var sky = MaterialLibrary.Get(day ? "SkyDay" : "SkyNight");
            if (sky != null)
            {
                RenderSettings.skybox = sky;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            }

            if (!day)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogColor = new Color(0.02f, 0.05f, 0.12f);
                RenderSettings.fogDensity = 0.022f;
            }
            else
            {
                RenderSettings.fog = false;
            }
        }
    }
}
#endif
