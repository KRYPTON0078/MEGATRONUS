using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// Glowing verse fragment dropped by the boss. Picking it up unlocks
    /// Zhang Xian and ends Chapter 1 - Part 1 (returns to the RC hub).
    /// </summary>
    public class CluePickup : MonoBehaviour
    {
        bool collected;

        public static CluePickup Spawn(Vector3 pos)
        {
            var root = new GameObject("CluePickup_VerseFragment");
            root.transform.position = pos;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", new Color(0.3f, 1f, 0.9f));
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", new Color(0.2f, 1f, 0.9f) * 4f);

            // Two interlocked cubes read as a floating shard.
            for (int i = 0; i < 2; i++)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Shard";
                cube.transform.SetParent(root.transform, false);
                cube.transform.localScale = Vector3.one * 0.45f;
                cube.transform.localRotation = Quaternion.Euler(45f, i * 45f, 45f);
                Object.Destroy(cube.GetComponent<Collider>());
                cube.GetComponent<Renderer>().sharedMaterial = mat;
            }

            var light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.3f, 1f, 0.9f);
            light.range = 8f;
            light.intensity = 2.2f;

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.6f;

            return root.AddComponent<CluePickup>();
        }

        void Update()
        {
            transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
            transform.position += Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.003f);
            MissionManager.Instance?.SetTarget(transform.position);
        }

        void OnTriggerEnter(Collider other)
        {
            if (collected)
                return;
            if (other.GetComponentInParent<KryptonController>() == null)
                return;

            collected = true;
            StartCoroutine(UnlockSequence());
        }

        bool showPage;
        string pageText = "";
        GUIStyle pageStyle;

        IEnumerator UnlockSequence()
        {
            var mm = MissionManager.Instance;
            CombatFeel.SparkBurst(transform.position, new Color(0.3f, 1f, 0.9f), 60);

            foreach (var r in GetComponentsInChildren<Renderer>())
                r.enabled = false;
            var glow = GetComponent<Light>();
            if (glow != null) glow.enabled = false;

            var player = FindAnyObjectByType<KryptonController>();
            if (player != null) player.enabled = false;
            mm?.ClearTarget();

            // Daniel's page, in his voice.
            var page = Cypher.Story.StoryScript.Seq("end");
            foreach (var l in page)
                if (l.speaker == "DANIEL") pageText += (pageText.Length > 0 ? "\n\n" : "") + l.text;
            showPage = true;
            yield return Say("end_01");
            yield return Say("end_02");
            yield return Say("end_03");
            yield return new WaitForSecondsRealtime(1.2f);
            showPage = false;

            // She calls the moment he finishes reading.
            yield return Say("end_04", phone: true);
            int chapter = mm != null ? mm.Chapter : 1;
            if (chapter == 2)
            {
                yield return Say("end_05");
                yield return Say("end_06", phone: true);
                yield return Say("teaser_01");
            }
            yield return new WaitForSecondsRealtime(0.8f);

            if (chapter == 2)
                mm?.ShowBanner("END OF CHAPTER 2",
                    "Next: Chapter 3 - The Rectorate. Essencia banked. Returning to the Residential College...",
                    5f, new Color(0.3f, 1f, 1f));
            else
            {
                CrewRoster.UnlockZhangXian();
                mm?.ShowBanner("END OF CHAPTER 1",
                    "Zhang Xian unlocked. Chapter 2: the Library. Essencia banked. Returning to the RC...",
                    5f, new Color(0.3f, 1f, 1f));
            }
            yield return new WaitForSeconds(5.2f);
            if (player != null) player.enabled = true;

            EssenceWallet.Instance?.BankAll();
            mm?.CompleteChapter();

            if (Cypher.Core.GameState.Instance != null)
                Cypher.Core.GameState.Instance.SetPeriod(Cypher.Core.PlayPeriod.Hub);
            SceneManager.LoadScene("RC_Hub", LoadSceneMode.Single);
        }

        static IEnumerator Say(string id, bool phone = false)
        {
            bool done = false;
            Cypher.Story.DialogueDirector.Say(id, () => done = true, phone);
            float guard = Time.unscaledTime + 30f;
            while (!done && Time.unscaledTime < guard) yield return null;
        }

        void OnGUI()
        {
            if (!showPage) return;
            pageStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 19, fontStyle = FontStyle.Italic, wordWrap = true, alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(0.12f, 0.1f, 0.08f) }, padding = new RectOffset(28, 28, 26, 26),
            };
            // Fit the whole letter above the subtitle box (bottom ~190 px).
            float w = Mathf.Min(560f, Screen.width * 0.44f);
            float room = Screen.height - 190f - 20f;
            var content = new GUIContent(pageText);
            float h = 0f;
            for (int size = Mathf.Clamp(Screen.height / 44, 12, 21); size >= 10; size--)
            {
                pageStyle.fontSize = size;
                h = pageStyle.CalcHeight(content, w);
                if (h <= room) break;
            }
            h = Mathf.Min(h, room);
            var r = new Rect(Screen.width * 0.06f, 20f + Mathf.Max(0f, (room - h) * 0.4f), w, h);
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(new Rect(r.x + 8, r.y + 10, r.width, r.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.93f, 0.89f, 0.8f, 0.97f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Label(r, pageText, pageStyle);
        }
    }
}
