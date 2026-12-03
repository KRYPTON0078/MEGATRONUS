#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Walkable Admissions / Registry office inside Administration Building N6:
    /// south doors, lobby, queue of students, staff desks, Chapter 1 enroll marker.
    /// </summary>
    public static class N6OfficeBuilder
    {
        const string RootName = "N6Office_Registry";
        const string MatDir = "Assets/_Project/Art/Materials/Campus";

        public static int AttachToCampusRoot(Transform campusRoot)
        {
            if (campusRoot == null) return 0;
            var old = campusRoot.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var bldg = FindBuilding(campusRoot, "N6");
            if (bldg == null)
            {
                Debug.LogWarning("[MEGATRONUS] N6 building missing — registry office not built.");
                return 0;
            }

            var bounds = RendererBounds(bldg);
            // South doors face Central Avenue (approach from lower Z).
            float doorX = Mathf.Clamp(54.5f, bounds.min.x + 6f, bounds.max.x - 6f);
            float doorZ = bounds.min.z;
            float doorY = 0f;
            float doorW = 4.2f;
            float doorH = 3.4f;
            float depth = 16f;
            float width = 14f;

            var root = new GameObject(RootName);
            root.transform.SetParent(campusRoot, false);
            root.transform.position = new Vector3(doorX, doorY, doorZ);

            var wood = Mat("M_N6Desk", new Color(0.28f, 0.18f, 0.1f), 0.35f, 0.05f);
            var wall = Mat("M_N6Wall", new Color(0.9f, 0.9f, 0.88f), 0.3f, 0f);
            var carpet = Mat("M_N6Carpet", new Color(0.22f, 0.28f, 0.38f), 0.25f, 0f);
            var frame = Mat("M_N6Frame", new Color(0.45f, 0.45f, 0.48f), 0.5f, 0.1f);
            var glass = Mat("M_N6Glass", new Color(0.4f, 0.5f, 0.6f, 0.45f), 0.95f, 0.05f);

            // Local +Z goes into the building (north).
            float mid = depth * 0.5f;
            Box(root.transform, "Floor", new Vector3(0f, 0.08f, mid), new Vector3(width, 0.16f, depth), carpet, true);
            Box(root.transform, "Ceiling", new Vector3(0f, doorH + 0.35f, mid), new Vector3(width, 0.2f, depth), wall, true);
            Box(root.transform, "Wall_E", new Vector3(width * 0.5f, doorH * 0.5f, mid), new Vector3(0.3f, doorH, depth), wall, true);
            Box(root.transform, "Wall_W", new Vector3(-width * 0.5f, doorH * 0.5f, mid), new Vector3(0.3f, doorH, depth), wall, true);
            Box(root.transform, "Wall_N", new Vector3(0f, doorH * 0.5f, depth), new Vector3(width, doorH, 0.3f), wall, true);
            float side = (width - doorW) * 0.5f;
            Box(root.transform, "Wall_S_L", new Vector3(-(doorW * 0.5f + side * 0.5f), doorH * 0.5f, 0.15f),
                new Vector3(side, doorH, 0.3f), wall, true);
            Box(root.transform, "Wall_S_R", new Vector3(doorW * 0.5f + side * 0.5f, doorH * 0.5f, 0.15f),
                new Vector3(side, doorH, 0.3f), wall, true);

            Box(root.transform, "Frame_Top", new Vector3(0f, doorH + 0.12f, -0.1f), new Vector3(doorW + 0.5f, 0.25f, 0.4f), frame, false);
            var hingeL = new GameObject("Hinge_L");
            hingeL.transform.SetParent(root.transform, false);
            hingeL.transform.localPosition = new Vector3(-doorW * 0.5f, 0f, -0.05f);
            Box(hingeL.transform, "Door_L", new Vector3(doorW * 0.25f, doorH * 0.5f, 0f),
                new Vector3(doorW * 0.48f, doorH, 0.1f), wood, false);
            var hingeR = new GameObject("Hinge_R");
            hingeR.transform.SetParent(root.transform, false);
            hingeR.transform.localPosition = new Vector3(doorW * 0.5f, 0f, -0.05f);
            Box(hingeR.transform, "Door_R", new Vector3(-doorW * 0.25f, doorH * 0.5f, 0f),
                new Vector3(doorW * 0.48f, doorH, 0.1f), wood, false);

            // Registry counters + glass.
            Box(root.transform, "Counter", new Vector3(0f, 0.55f, 11.5f), new Vector3(10f, 1.1f, 0.7f), wood, true);
            Box(root.transform, "GlassPane", new Vector3(0f, 1.7f, 11.5f), new Vector3(9.5f, 1.2f, 0.08f), glass, false);
            Box(root.transform, "StaffDesk_A", new Vector3(-3.2f, 0.45f, 13.2f), new Vector3(2.2f, 0.9f, 1.2f), wood, true);
            Box(root.transform, "StaffDesk_B", new Vector3(3.2f, 0.45f, 13.2f), new Vector3(2.2f, 0.9f, 1.2f), wood, true);
            Box(root.transform, "Monitor_A", new Vector3(-3.2f, 1.15f, 13.2f), new Vector3(0.55f, 0.45f, 0.1f), frame, false);
            Box(root.transform, "Monitor_B", new Vector3(3.2f, 1.15f, 13.2f), new Vector3(0.55f, 0.45f, 0.1f), frame, false);
            Box(root.transform, "QueueRope_L", new Vector3(-2.2f, 0.5f, 6f), new Vector3(0.08f, 1f, 6f), frame, false);
            Box(root.transform, "QueueRope_R", new Vector3(2.2f, 0.5f, 6f), new Vector3(0.08f, 1f, 6f), frame, false);

            SpawnNpc(root.transform, "Staff_Registrar", new Vector3(0f, 0f, 13.5f), new Color(0.25f, 0.32f, 0.45f));
            SpawnNpc(root.transform, "Staff_Clerk", new Vector3(-3.2f, 0f, 13.6f), new Color(0.35f, 0.3f, 0.4f));
            // Students queuing toward the counter.
            float[] qz = { 3.2f, 4.6f, 6.0f, 7.4f, 8.8f };
            for (int i = 0; i < qz.Length; i++)
            {
                float x = (i % 2 == 0) ? -0.6f : 0.55f;
                SpawnNpc(root.transform, "Student_Queue_" + i, new Vector3(x, 0f, qz[i]),
                    Color.HSVToRGB(0.08f + i * 0.07f, 0.35f, 0.75f));
            }

            var mark = new GameObject("Ch1_RegistryDeskMarker");
            mark.transform.SetParent(root.transform, false);
            mark.transform.localPosition = new Vector3(0f, 1.4f, 10.2f);

            var passGo = new GameObject("PassageTrigger");
            passGo.transform.SetParent(root.transform, false);
            passGo.transform.localPosition = new Vector3(0f, doorH * 0.5f, mid - 1f);
            var box = passGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(width + 4f, doorH + 1f, depth + 6f);
            var passage = passGo.AddComponent<Cypher.Systems.LibraryDoorPassage>();
            passage.Bind(bldg.GetComponentsInChildren<MeshCollider>(true), hingeL.transform, hingeR.transform);

            Debug.Log($"[MEGATRONUS] N6 registry office built at {root.transform.position}.");
            return 1;
        }

        static void SpawnNpc(Transform parent, string name, Vector3 local, Color shirt)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local + Vector3.up * 0.9f;
            go.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", shirt);
            mat.color = shirt;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static Transform FindBuilding(Transform campusRoot, string code)
        {
            var buildings = campusRoot.Find("Buildings");
            if (buildings == null) return null;
            foreach (Transform t in buildings)
                if (t.name.StartsWith("B_" + code + "_"))
                    return t;
            return null;
        }

        static Bounds RendererBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, new Vector3(40f, 20f, 40f));
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, bool collide)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collide) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return go;
        }

        static Material Mat(string name, Color color, float smooth, float metal)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                System.IO.Directory.CreateDirectory(MatDir);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metal);
            if (color.a < 0.99f) { mat.SetFloat("_Surface", 1f); mat.renderQueue = 3000; }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
#endif
