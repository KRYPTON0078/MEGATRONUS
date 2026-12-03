using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.InputSys;
using Cypher.Player;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// GTA / NFS-style radar: circular minimap bottom-left with distance to the mission,
    /// and a full campus map on [M] showing player + next objective.
    /// </summary>
    public class CampusMapUI : MonoBehaviour
    {
        struct Blip
        {
            public string label;
            public Vector3 world;
            public Color color;
            public bool mission;
        }

        static readonly Blip[] Landmarks =
        {
            new Blip { label = "N6 Registry", world = new Vector3(55f, 0f, 566f), color = new Color(1f, 0.85f, 0.3f) },
            new Blip { label = "Library E2", world = new Vector3(70f, 0f, 177f), color = new Color(0.4f, 0.85f, 1f) },
            new Blip { label = "FST E11", world = new Vector3(95f, 0f, -160f), color = new Color(0.7f, 0.9f, 0.5f) },
            new Blip { label = "Fountain", world = new Vector3(0f, 0f, 20f), color = new Color(0.6f, 0.7f, 1f) },
            new Blip { label = "Plaza", world = new Vector3(0f, 0f, 0f), color = new Color(0.8f, 0.8f, 0.8f) },
        };

        bool fullMap;
        Texture2D white;
        Texture2D circleMask;
        GUIStyle distStyle;
        GUIStyle labelStyle;
        GUIStyle titleStyle;

        void Awake()
        {
            white = Texture2D.whiteTexture;
            circleMask = MakeCircle(128);
        }

        void Update()
        {
            string scene = SceneManager.GetActiveScene().name;
            bool campus = scene.StartsWith("Campus_") || scene == "Intro_Story";
            if (!campus) { fullMap = false; return; }

            if (GameInput.MapDown) fullMap = !fullMap;
            if (fullMap && GameInput.CancelDown) fullMap = false;
        }

        void OnGUI()
        {
            string scene = SceneManager.GetActiveScene().name;
            bool campus = scene.StartsWith("Campus_") || scene == "Intro_Story";
            if (!campus) return;

            EnsureStyles();
            var player = FindAnyObjectByType<KryptonController>();
            if (player == null) return;

            Vector3 p = player.transform.position;
            float yaw = player.transform.eulerAngles.y;
            var mm = MissionManager.Instance;
            Vector3? mission = mm != null && mm.HasTarget ? mm.TargetPos : (Vector3?)null;
            float dist = mission.HasValue ? Vector3.Distance(p, mission.Value) : -1f;

            DrawMinimap(p, yaw, mission, dist);
            if (fullMap) DrawFullMap(p, yaw, mission, dist);
        }

        void DrawMinimap(Vector3 player, float yawDeg, Vector3? mission, float dist)
        {
            float size = Mathf.Clamp(Screen.height * 0.22f, 140f, 220f);
            float pad = 18f;
            // Sit above Cesium / Google attribution captions at the bottom edge.
            float captionClearance = 72f;
            var rect = new Rect(pad, Screen.height - size - pad - 28f - captionClearance, size, size);

            // Frame + dark disc.
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.DrawTexture(new Rect(rect.x - 4f, rect.y - 4f, rect.width + 8f, rect.height + 8f), circleMask);
            GUI.color = new Color(0.05f, 0.12f, 0.14f, 0.92f);
            GUI.DrawTexture(rect, circleMask);

            float range = 120f; // metres shown on radar radius
            Vector2 center = new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f);

            // Landmarks.
            foreach (var b in Landmarks)
                DrawRadarBlip(center, size, player, yawDeg, b.world, range, b.color, 5f);

            if (mission.HasValue)
                DrawRadarBlip(center, size, player, yawDeg, mission.Value, range, new Color(0.2f, 1f, 1f), 8f);

            // Player arrow (center).
            GUI.color = new Color(1f, 1f, 1f, 1f);
            DrawPlayerArrow(center, 10f);

            // Ring outline.
            GUI.color = new Color(0.35f, 0.95f, 1f, 0.85f);
            GUI.DrawTexture(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, 3f), white);
            GUI.DrawTexture(new Rect(rect.x - 2f, rect.yMax - 1f, rect.width + 4f, 3f), white);

            GUI.color = Color.white;
            string line = dist >= 0f
                ? $"OBJECTIVE  {dist:0} m"
                : "OBJECTIVE  —";
            GUI.Label(new Rect(pad, rect.yMax + 4f, size + 40f, 22f), line, distStyle);
            GUI.Label(new Rect(pad, rect.y - 18f, size, 18f), "[M] Map", labelStyle);
        }

        void DrawFullMap(Vector3 player, float yawDeg, Vector3? mission, float dist)
        {
            // Dim backdrop.
            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
            GUI.color = Color.white;

            float mapW = Mathf.Min(Screen.width * 0.78f, 980f);
            float mapH = Mathf.Min(Screen.height * 0.78f, 720f);
            var area = new Rect((Screen.width - mapW) * 0.5f, (Screen.height - mapH) * 0.5f, mapW, mapH);

            GUI.color = new Color(0.04f, 0.09f, 0.1f, 0.98f);
            GUI.DrawTexture(area, white);
            GUI.color = new Color(0.3f, 0.9f, 1f, 0.55f);
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, 2f), white);
            GUI.DrawTexture(new Rect(area.x, area.yMax - 2f, area.width, 2f), white);
            GUI.color = Color.white;

            GUI.Label(new Rect(area.x + 16f, area.y + 10f, 400f, 28f), "UNIVERSITY OF MACAU", titleStyle);
            GUI.Label(new Rect(area.xMax - 220f, area.y + 12f, 200f, 24f), "[M] / Esc close", labelStyle);

            // Campus extents covering N6 (z~600) down past FST (z~-200).
            const float minX = -220f, maxX = 260f, minZ = -220f, maxZ = 680f;
            Rect WorldToMap(Vector3 w)
            {
                float u = Mathf.InverseLerp(minX, maxX, w.x);
                float v = Mathf.InverseLerp(minZ, maxZ, w.z);
                float x = area.x + 40f + u * (area.width - 80f);
                float y = area.yMax - 50f - v * (area.height - 90f);
                return new Rect(x - 4f, y - 4f, 8f, 8f);
            }

            // Soft campus plate.
            GUI.color = new Color(0.12f, 0.28f, 0.22f, 0.55f);
            var plate = WorldToMap(new Vector3(minX, 0f, minZ));
            var plate2 = WorldToMap(new Vector3(maxX, 0f, maxZ));
            GUI.DrawTexture(Rect.MinMaxRect(
                Mathf.Min(plate.x, plate2.x), Mathf.Min(plate.y, plate2.y),
                Mathf.Max(plate.xMax, plate2.xMax), Mathf.Max(plate.yMax, plate2.yMax)), white);

            foreach (var b in Landmarks)
            {
                var r = WorldToMap(b.world);
                r.width = r.height = 10f;
                GUI.color = b.color;
                GUI.DrawTexture(r, white);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x + 12f, r.y - 4f, 140f, 18f), b.label, labelStyle);
            }

            if (mission.HasValue)
            {
                var r = WorldToMap(mission.Value);
                r.x -= 4f; r.y -= 4f; r.width = r.height = 16f;
                GUI.color = new Color(0.2f, 1f, 1f, 1f);
                GUI.DrawTexture(r, white);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x + 18f, r.y - 2f, 180f, 18f), "NEXT OBJECTIVE", distStyle);
            }

            // Player.
            var pr = WorldToMap(player);
            pr.x -= 5f; pr.y -= 5f; pr.width = pr.height = 14f;
            GUI.color = Color.white;
            GUI.DrawTexture(pr, white);
            DrawPlayerArrow(new Vector2(pr.x + 7f, pr.y + 7f), 12f);

            string footer = dist >= 0f
                ? $"You are here · Objective {dist:0} m ahead"
                : "You are here";
            GUI.Label(new Rect(area.x + 16f, area.yMax - 36f, area.width - 32f, 24f), footer, distStyle);
            GUI.color = Color.white;
        }

        void DrawRadarBlip(Vector2 center, float size, Vector3 player, float yawDeg, Vector3 world, float range, Color color, float pixel)
        {
            Vector3 delta = world - player;
            delta.y = 0f;
            // Player-forward-up radar: rotate world delta into player local XZ.
            float rad = -yawDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            float lx = delta.x * cos - delta.z * sin;
            float lz = delta.x * sin + delta.z * cos;
            float nx = lx / range;
            float nz = lz / range;
            float mag = Mathf.Sqrt(nx * nx + nz * nz);
            if (mag > 0.92f) { nx *= 0.92f / mag; nz *= 0.92f / mag; }
            float px = center.x + nx * (size * 0.5f - 8f);
            float py = center.y - nz * (size * 0.5f - 8f);
            GUI.color = color;
            GUI.DrawTexture(new Rect(px - pixel * 0.5f, py - pixel * 0.5f, pixel, pixel), white);
        }

        void DrawPlayerArrow(Vector2 center, float s)
        {
            GUI.color = new Color(1f, 1f, 1f, 1f);
            // Simple chevron pointing up (forward on radar).
            GUI.DrawTexture(new Rect(center.x - 2f, center.y - s * 0.55f, 4f, s), white);
            GUI.DrawTexture(new Rect(center.x - s * 0.35f, center.y - 2f, s * 0.7f, 4f), white);
        }

        void EnsureStyles()
        {
            if (distStyle != null) return;
            distStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.55f, 1f, 1f) }
            };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = new Color(0.75f, 0.9f, 0.95f) }
            };
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22, fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.55f, 1f, 1f) }
            };
        }

        static Texture2D MakeCircle(int res)
        {
            var t = new Texture2D(res, res, TextureFormat.RGBA32, false);
            float r = res * 0.5f;
            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                float a = d <= 0.98f ? 1f : Mathf.Clamp01(1f - (d - 0.98f) / 0.02f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            return t;
        }
    }
}
