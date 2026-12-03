#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Cuts a west-door entrance into Wu Yee Sun Library (E2): real door leaves, lobby shell,
    /// and chapter-2 mission markers so the player can walk / warp inside and continue the plot.
    /// </summary>
    public static class LibraryEntranceBuilder
    {
        const string RootName = "LibraryEntrance_E2";
        const string MatDir = "Assets/_Project/Art/Materials/Campus";

        public static int AttachToCampusRoot(Transform campusRoot)
        {
            if (campusRoot == null) return 0;

            var old = campusRoot.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var bldg = FindBuilding(campusRoot, "E2");
            if (bldg == null)
            {
                Debug.LogWarning("[MEGATRONUS] E2 library building missing — entrance not built.");
                return 0;
            }

            var bounds = RendererBounds(bldg);
            // West door on Interdisciplinarity Street (approach from x smaller than the shell).
            float doorX = bounds.min.x;
            float doorZ = Mathf.Clamp(177.2f, bounds.min.z + 8f, bounds.max.z - 8f);
            // OSM shells can dip below y=0 in their mesh bounds — pin the doors to the walkable ground.
            float doorY = 0f;
            float doorW = 4.4f;
            float doorH = 3.6f;
            float lobbyDepth = 14f;
            float lobbyWidth = 10f;

            var root = new GameObject(RootName);
            root.transform.SetParent(campusRoot, false);
            root.transform.position = new Vector3(doorX, doorY, doorZ);

            var wood = Mat("M_LibraryDoor", new Color(0.22f, 0.12f, 0.07f), 0.35f, 0.05f);
            var frame = Mat("M_LibraryFrame", new Color(0.55f, 0.52f, 0.48f), 0.55f, 0.1f);
            var floor = Mat("M_LibraryFloor", new Color(0.62f, 0.58f, 0.5f), 0.4f, 0f);
            var wall = Mat("M_LibraryInterior", new Color(0.86f, 0.84f, 0.78f), 0.35f, 0f);
            var glass = Mat("M_LibraryDoorGlass", new Color(0.35f, 0.45f, 0.55f, 0.55f), 0.95f, 0.05f);

            // Door frame on the west face.
            Box(root.transform, "Frame_Top", new Vector3(-0.15f, doorH + 0.15f, 0f), new Vector3(0.45f, 0.3f, doorW + 0.6f), frame, false);
            Box(root.transform, "Frame_L", new Vector3(-0.15f, doorH * 0.5f, -(doorW * 0.5f + 0.2f)), new Vector3(0.45f, doorH, 0.4f), frame, false);
            Box(root.transform, "Frame_R", new Vector3(-0.15f, doorH * 0.5f, doorW * 0.5f + 0.2f), new Vector3(0.45f, doorH, 0.4f), frame, false);
            Box(root.transform, "Canopy", new Vector3(-1.6f, doorH + 0.35f, 0f), new Vector3(3.2f, 0.22f, doorW + 1.2f), frame, false);

            var hingeL = new GameObject("Hinge_L");
            hingeL.transform.SetParent(root.transform, false);
            hingeL.transform.localPosition = new Vector3(-0.05f, 0f, -doorW * 0.5f);
            var leafL = Box(hingeL.transform, "DoorLeaf_L", new Vector3(0f, doorH * 0.5f, doorW * 0.25f),
                new Vector3(0.12f, doorH, doorW * 0.48f), wood, false);
            Box(leafL.transform, "Glass_L", new Vector3(-0.02f, 0.05f, 0f), new Vector3(0.04f, 0.55f, 0.7f), glass, false);

            var hingeR = new GameObject("Hinge_R");
            hingeR.transform.SetParent(root.transform, false);
            hingeR.transform.localPosition = new Vector3(-0.05f, 0f, doorW * 0.5f);
            var leafR = Box(hingeR.transform, "DoorLeaf_R", new Vector3(0f, doorH * 0.5f, -doorW * 0.25f),
                new Vector3(0.12f, doorH, doorW * 0.48f), wood, false);
            Box(leafR.transform, "Glass_R", new Vector3(-0.02f, 0.05f, 0f), new Vector3(0.04f, 0.55f, 0.7f), glass, false);

            // Interior lobby carved into the west wing (local +X goes into the building).
            float midX = lobbyDepth * 0.5f;
            Box(root.transform, "LobbyFloor", new Vector3(midX, 0.08f, 0f), new Vector3(lobbyDepth, 0.16f, lobbyWidth), floor, true);
            Box(root.transform, "LobbyCeiling", new Vector3(midX, doorH + 0.4f, 0f), new Vector3(lobbyDepth, 0.2f, lobbyWidth), wall, true);
            Box(root.transform, "LobbyWall_N", new Vector3(midX, doorH * 0.5f, lobbyWidth * 0.5f), new Vector3(lobbyDepth, doorH, 0.35f), wall, true);
            Box(root.transform, "LobbyWall_S", new Vector3(midX, doorH * 0.5f, -lobbyWidth * 0.5f), new Vector3(lobbyDepth, doorH, 0.35f), wall, true);
            Box(root.transform, "LobbyWall_E", new Vector3(lobbyDepth, doorH * 0.5f, 0f), new Vector3(0.35f, doorH, lobbyWidth), wall, true);
            // West wall segments leave the door gap open to the street.
            float side = (lobbyWidth - doorW) * 0.5f;
            if (side > 0.4f)
            {
                Box(root.transform, "LobbyWall_W_L", new Vector3(0.2f, doorH * 0.5f, -(doorW * 0.5f + side * 0.5f)),
                    new Vector3(0.35f, doorH, side), wall, true);
                Box(root.transform, "LobbyWall_W_R", new Vector3(0.2f, doorH * 0.5f, doorW * 0.5f + side * 0.5f),
                    new Vector3(0.35f, doorH, side), wall, true);
            }

            // Props: loan desk + study nook so the space reads as the library interior.
            Box(root.transform, "LoanDesk", new Vector3(6.5f, 0.55f, -2.2f), new Vector3(3.2f, 1.1f, 1.1f), wood, true);
            Box(root.transform, "DeskMonitor", new Vector3(6.5f, 1.25f, -2.2f), new Vector3(0.7f, 0.55f, 0.12f), frame, false);
            Box(root.transform, "StudyTable", new Vector3(10.5f, 0.45f, 2.4f), new Vector3(2.4f, 0.9f, 1.4f), wood, true);
            Box(root.transform, "Bookcase", new Vector3(12.8f, 1.4f, -3.5f), new Vector3(0.5f, 2.8f, 3.5f), wood, true);

            var deskMark = new GameObject("Ch2_LibraryDeskMarker");
            deskMark.transform.SetParent(root.transform, false);
            deskMark.transform.localPosition = new Vector3(6.5f, 1.4f, -1.2f);

            var studyMark = new GameObject("Ch2_StudyRoomMarker");
            studyMark.transform.SetParent(root.transform, false);
            studyMark.transform.localPosition = new Vector3(10.5f, 1.4f, 2.4f);

            // Passage trigger spans the street approach + lobby so shell collision drops while inside.
            var passGo = new GameObject("PassageTrigger");
            passGo.transform.SetParent(root.transform, false);
            passGo.transform.localPosition = new Vector3(midX - 1f, doorH * 0.5f, 0f);
            var box = passGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(lobbyDepth + 6f, doorH + 1f, lobbyWidth + 2f);
            var passage = passGo.AddComponent<Cypher.Systems.LibraryDoorPassage>();
            var shells = bldg.GetComponentsInChildren<MeshCollider>(true);
            passage.Bind(shells, hingeL.transform, hingeR.transform);

            Debug.Log($"[MEGATRONUS] E2 library entrance built at {root.transform.position} (doors + lobby + Ch2 markers).");
            return 1;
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
            if (color.a < 0.99f)
            {
                mat.SetFloat("_Surface", 1f);
                mat.renderQueue = 3000;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
#endif
