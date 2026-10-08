using UnityEngine;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// One Joy text / romance beat for Taipa outing (Ch1 youth stub).
    /// </summary>
    public class JoyTextBeat : MonoBehaviour
    {
        [SerializeField] bool shown;
        [TextArea] [SerializeField] string joyMessage =
            "Unknown number: The manuscripts keep rewriting themselves. Meet me at Rua da Cunha? - Z.X.";
        [TextArea] [SerializeField] string choiceA = "I'll be there.";
        [TextArea] [SerializeField] string choiceB = "After the midterm.";

        bool waitingForChoice;

        void Start()
        {
            // Auto-show once when day campus loads so the romance beat is findable.
            Invoke(nameof(TriggerBeat), 1.5f);
        }

        public void TriggerBeat()
        {
            if (shown)
                return;

            shown = true;
            waitingForChoice = true;
            visibleHint = true;
            Debug.Log($"[MEGATRONUS] SMS â€” {joyMessage}");
            Debug.Log($"[MEGATRONUS] [1] {choiceA}  [2] {choiceB}");
        }

        bool visibleHint;

        void OnGUI()
        {
            if (!visibleHint || !waitingForChoice)
                return;

            GUILayout.BeginArea(new Rect(Screen.width * 0.5f - 200f, 40f, 400f, 140f), "Zhang Xian - Text", "window");
            GUILayout.Label(joyMessage);
            if (GUILayout.Button("1) " + choiceA))
                Resolve(true);
            if (GUILayout.Button("2) " + choiceB))
                Resolve(false);
            GUILayout.EndArea();
        }

        void Update()
        {
            if (!waitingForChoice)
                return;

            if (Input.GetKeyDown(KeyCode.Alpha1))
                Resolve(true);
            if (Input.GetKeyDown(KeyCode.Alpha2))
                Resolve(false);
        }

        void Resolve(bool goNow)
        {
            waitingForChoice = false;
            visibleHint = false;
            Debug.Log(goNow
                ? "[MEGATRONUS] You: I'll be there. (Zhang Xian Laco +1)"
                : "[MEGATRONUS] You: After the midterm. (Zhang Xian understands)");

            if (goNow && ResonanceState.Instance != null)
                ResonanceState.Instance.SetJoyRank(ResonanceState.Instance.JoySocialRank + 1);
        }
    }
}
