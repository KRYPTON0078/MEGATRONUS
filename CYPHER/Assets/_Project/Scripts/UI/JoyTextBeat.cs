using UnityEngine;
using Cypher.InputSys;
using Cypher.Story;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// Opening phone text from Z.X. on the day campus, with a reply choice (keys 1 / 2).
    /// "Who is this?" raises the Zhang Xian bond; both replies get a text back.
    /// </summary>
    public class JoyTextBeat : MonoBehaviour
    {
        [SerializeField] bool shown;

        bool waitingForChoice;
        string reply;
        float replyUntil;
        float shownAt;

        void Start()
        {
            var mm = MissionManager.Instance;
            if (mm != null && mm.Chapter > 1 && mm.Step == Ch1Step.Enroll)
                DialogueDirector.Say("intro", TriggerBeat);
            else
                Invoke(nameof(TriggerBeat), 1.5f);
        }

        public void TriggerBeat()
        {
            if (shown)
                return;
            shown = true;
            waitingForChoice = true;
            shownAt = Time.unscaledTime;
        }

        void Update()
        {
            if (!waitingForChoice)
                return;
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.JoystickButton3))
                Resolve(true);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.JoystickButton0) || GameInput.InteractDown)
                Resolve(false);
            // Never sit on top of a voiced scene, and do not wait forever for a reply.
            else if (Time.unscaledTime - shownAt > 20f || (DialogueDirector.Instance != null && DialogueDirector.Instance.IsPlaying))
            {
                waitingForChoice = false;
                reply = null;
            }
        }

        void Resolve(bool askWho)
        {
            waitingForChoice = false;
            reply = StoryScript.Get(askWho ? "text_a_reply" : "text_b_reply").text;
            replyUntil = Time.unscaledTime + 5f;
            if (askWho && ResonanceState.Instance != null)
                ResonanceState.Instance.SetJoyRank(ResonanceState.Instance.JoySocialRank + 1);
        }

        GUIStyle head, body, choice;

        void OnGUI()
        {
            bool showReply = reply != null && Time.unscaledTime < replyUntil;
            if (!waitingForChoice && !showReply)
                return;

            head ??= new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.35f, 0.8f) } };
            body ??= new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, normal = { textColor = new Color(0.95f, 0.97f, 1f) } };
            choice ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.4f, 0.95f, 1f) } };

            float w = 380f, h = waitingForChoice ? 190f : 110f;
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - shownAt) / 0.35f));
            var r = new Rect(Screen.width - (w + 28f) * slide, 120f, w, h);

            GUI.color = new Color(0.03f, 0.03f, 0.07f, 0.82f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.35f, 0.8f, 1f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(r.x + 16f, r.y + 10f, w - 32f, 20f), "UNKNOWN NUMBER  -  NEW MESSAGE", head);
            if (waitingForChoice)
            {
                GUI.Label(new Rect(r.x + 16f, r.y + 32f, w - 32f, 96f), StoryScript.Get("text_01").text, body);
                GUI.Label(new Rect(r.x + 16f, r.y + 132f, w - 32f, 22f), "[1]  " + StoryScript.Get("text_a").text, choice);
                GUI.Label(new Rect(r.x + 16f, r.y + 156f, w - 32f, 22f), "[2]  " + StoryScript.Get("text_b").text, choice);
            }
            else
            {
                GUI.Label(new Rect(r.x + 16f, r.y + 34f, w - 32f, 70f), reply, body);
            }
        }
    }
}
