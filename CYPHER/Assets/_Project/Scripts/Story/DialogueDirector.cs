using System;
using System.Collections;
using UnityEngine;
using Cypher.InputSys;

namespace Cypher.Story
{
    /// <summary>
    /// Plays voiced story lines with subtitles (bottom bar, speaker colour, phone-call badge).
    /// Survives scene loads; one sequence at a time (a new Play interrupts the current one).
    /// Enter skips the current line.
    /// </summary>
    public class DialogueDirector : MonoBehaviour
    {
        public static DialogueDirector Instance { get; private set; }

        AudioSource voice;
        Coroutine running;
        StoryLine current;
        bool phone;
        float lineStart;
        bool skip;

        public bool IsPlaying => running != null;

        public static DialogueDirector EnsureExists()
        {
            if (Instance != null)
                return Instance;
            var go = new GameObject("DialogueDirector");
            DontDestroyOnLoad(go);
            return go.AddComponent<DialogueDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 0f;
            voice.playOnAwake = false;
            voice.volume = 1f;
            voice.ignoreListenerPause = true;
        }

        public static void Say(string prefixOrId, Action onDone = null, bool phoneCall = false)
        {
            var seq = StoryScript.Seq(prefixOrId);
            if (seq.Length == 0)
                seq = new[] { StoryScript.Get(prefixOrId) };
            EnsureExists().Play(seq, onDone, phoneCall);
        }

        public void Play(StoryLine[] lines, Action onDone = null, bool phoneCall = false)
        {
            if (running != null)
                StopCoroutine(running);
            running = StartCoroutine(Run(lines, onDone, phoneCall));
        }

        public void Stop()
        {
            if (running != null)
                StopCoroutine(running);
            running = null;
            current = null;
            voice.Stop();
        }

        IEnumerator Run(StoryLine[] lines, Action onDone, bool phoneCall)
        {
            phone = phoneCall;
            foreach (var line in lines)
            {
                current = line;
                lineStart = Time.unscaledTime;
                skip = false;
                var clip = line.Voice;
                float duration = clip != null
                    ? clip.length + 0.35f
                    : Mathf.Clamp(line.text.Length / 14f, 2.2f, 9f);
                voice.Stop();
                if (clip != null)
                {
                    voice.clip = clip;
                    voice.Play();
                }
                while (!skip && Time.unscaledTime - lineStart < duration)
                    yield return null;
            }
            voice.Stop();
            current = null;
            running = null;
            onDone?.Invoke();
        }

        void Update()
        {
            if (current != null && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || GameInput.InteractDown))
                skip = true;
        }

        public static Color SpeakerColor(string speaker) => speaker switch
        {
            "KRYPTON" => new Color(0.35f, 0.95f, 1f),
            "ZHANG XIAN" => new Color(1f, 0.35f, 0.8f),
            "UNKNOWN NUMBER" => new Color(1f, 0.35f, 0.8f),
            "REGISTRAR" => new Color(1f, 0.75f, 0.3f),
            "DANIEL" => new Color(1f, 0.92f, 0.6f),
            _ => new Color(0.92f, 0.94f, 1f),
        };

        GUIStyle nameStyle, textStyle, badgeStyle;

        void OnGUI()
        {
            if (current == null)
                return;

            nameStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            textStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, richText = false };
            badgeStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

            float w = Mathf.Min(980f, Screen.width - 80f);
            // Scale type to the window and grow the box to fit the full line, not the typed part.
            textStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 34f), 14, 22);
            float textH = textStyle.CalcHeight(new GUIContent(current.text), w - 44f);
            float h = Mathf.Max(96f, textH + 52f);
            var box = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 46f, w, h);
            float fadeIn = Mathf.Clamp01((Time.unscaledTime - lineStart) / 0.18f);
            var accent = SpeakerColor(current.speaker);

            GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.72f * fadeIn);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = new Color(accent.r, accent.g, accent.b, fadeIn);
            GUI.DrawTexture(new Rect(box.x, box.y, 4f, box.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(box.x, box.y, box.width * 0.22f, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float x = box.x + 22f;
            if (phone)
            {
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.9f * fadeIn);
                GUI.DrawTexture(new Rect(x, box.y + 12f, 74f, 20f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                badgeStyle.normal.textColor = Color.black;
                GUI.Label(new Rect(x, box.y + 12f, 74f, 20f), "CALL", badgeStyle);
                x += 86f;
            }

            nameStyle.normal.textColor = new Color(accent.r, accent.g, accent.b, fadeIn);
            GUI.Label(new Rect(x, box.y + 10f, box.width - 60f, 24f), current.speaker, nameStyle);

            int chars = Mathf.Min(current.text.Length, Mathf.FloorToInt((Time.unscaledTime - lineStart) * 55f) + 1);
            var rect = new Rect(box.x + 22f, box.y + 38f, box.width - 44f, box.height - 44f);
            textStyle.normal.textColor = new Color(0f, 0f, 0f, 0.8f * fadeIn);
            GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), current.text.Substring(0, chars), textStyle);
            textStyle.normal.textColor = new Color(0.95f, 0.97f, 1f, fadeIn);
            GUI.Label(rect, current.text.Substring(0, chars), textStyle);
        }
    }
}
