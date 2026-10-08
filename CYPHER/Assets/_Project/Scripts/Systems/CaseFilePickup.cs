using UnityEngine;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// Redacted case-file collectible near the Admissions block (N6):
    /// Daniel's "voluntary withdrawal" file. Walk in, press E, read the file.
    /// Pure texture for the conspiracy - not required to finish the mission.
    /// </summary>
    public class CaseFilePickup : MonoBehaviour
    {
        const string FileText =
            "UNIVERSITY OF MACAU - INCIDENT FILE 037/RE\n" +
            "CLASSIFICATION: RECTORATE EYES ONLY\n" +
            "-------------------------------------------\n" +
            "SUBJECT: [REDACTED], Daniel  |  FST, Year 4\n" +
            "DATE: [REDACTED], 03:12 - curfew active\n\n" +
            "Subject last observed on CCTV heading toward\n" +
            "the lake perimeter. Feed loss 03:12-04:40\n" +
            "attributed to 'maintenance'.\n\n" +
            "Essencia reading at site: 9.7 (nominal: 0.3)\n" +
            "Seal integrity, sector 4: [REDACTED]\n\n" +
            "RULING: VOLUNTARY WITHDRAWAL.\n" +
            "Family informed accordingly. Dormitory\n" +
            "sanitized per protocol NOITE-9.\n\n" +
            "NOTE (handwritten): He was carrying a staff.\n" +
            "Where did a fourth-year get a STAFF? - L.W.";

        bool playerInside;
        bool read;

        public static CaseFilePickup Spawn(Vector3 pos)
        {
            var root = new GameObject("CaseFile_037");
            root.transform.position = pos;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.9f, 0.75f, 0.4f));
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.2f) * 1.5f);

            var folder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            folder.name = "Folder";
            folder.transform.SetParent(root.transform, false);
            folder.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            folder.transform.localScale = new Vector3(0.35f, 0.05f, 0.5f);
            var folderCol = folder.GetComponent<Collider>();
            if (Application.isPlaying) Object.Destroy(folderCol);
            else Object.DestroyImmediate(folderCol); // also spawned at scene-build time
            folder.GetComponent<Renderer>().sharedMaterial = mat;

            var light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.3f);
            light.range = 4f;
            light.intensity = 1.4f;

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 2.2f;

            return root.AddComponent<CaseFilePickup>();
        }

        void Update()
        {
            var folder = transform.Find("Folder");
            if (folder != null && !read)
                folder.localPosition = new Vector3(0f, 0.9f + Mathf.Sin(Time.time * 2.2f) * 0.06f, 0f);

            if (playerInside && Input.GetKeyDown(KeyCode.E))
            {
                if (!read)
                {
                    read = true;
                    MissionManager.Instance?.ShowBanner("CASE FILE 037 RECOVERED",
                        "\"Voluntary withdrawal.\" Sure. Daniel's file - someone left it where you'd find it.",
                        4f, new Color(1f, 0.75f, 0.3f));
                }
                else
                {
                    read = false; // toggle the overlay closed
                }
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<KryptonController>() != null)
                playerInside = true;
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<KryptonController>() != null)
                playerInside = false;
        }

        void OnGUI()
        {
            if (!playerInside) return;

            var hint = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.85f, 0.5f) }
            };

            if (!read)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 220f, Screen.height - 96f, 440f, 26f),
                    "[E] Read the abandoned case file", hint);
                return;
            }

            // The redacted file overlay.
            float w = 460f, h = 420f;
            var rect = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            GUI.color = new Color(0.06f, 0.05f, 0.03f, 0.94f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var body = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.UpperLeft,
                wordWrap = false,
                normal = { textColor = new Color(0.95f, 0.85f, 0.6f) }
            };
            GUI.Label(new Rect(rect.x + 22f, rect.y + 18f, w - 44f, h - 60f), FileText, body);
            GUI.Label(new Rect(rect.x, rect.yMax - 30f, w, 22f), "[E] close", hint);
        }
    }
}
