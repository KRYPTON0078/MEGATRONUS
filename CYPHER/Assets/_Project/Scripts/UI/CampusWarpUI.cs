using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.Core;
using Cypher.Player;
using Cypher.Systems;
using Cypher.InputSys;
// CharacterController is UnityEngine.CharacterController

namespace Cypher.UI
{
    /// <summary>
    /// In-campus quick travel (T or the on-screen button) so you don't have to run across UM.
    /// Destinations snap to RealGround / Cesium tiles when available.
    /// </summary>
    public class CampusWarpUI : MonoBehaviour
    {
        struct Dest
        {
            public string label;
            public Vector3 pos;
            public float yaw;
            public Dest(string l, Vector3 p, float y) { label = l; pos = p; yaw = y; }
        }

        static readonly Dest[] Spots =
        {
            new("N6 Registry Doors", new Vector3(55f, 2f, 560f), 0f),
            new("Library Doors (E2)", new Vector3(62f, 2f, 177f), 90f),
            new("Library Lobby", new Vector3(76f, 2f, 177f), 90f),
            new("E2 Approach Lake", new Vector3(42f, 2f, 168f), 40f),
            new("Library Lawn", new Vector3(200f, 2f, 220f), 200f),
            new("Fountain Plaza", new Vector3(0f, 2f, 20f), 0f),
            new("FST E11", new Vector3(95f, 2f, -160f), 0f),
            new("Central Avenue", new Vector3(40f, 2f, 120f), 35f),
            new("Alumni Bridge", new Vector3(-140f, 2f, 190f), 90f),
        };

        bool open;
        bool pendingOpen;

        public void OpenNextFrame() => pendingOpen = true;

        void Update()
        {
            if (pendingOpen) { pendingOpen = false; open = true; }
            if (GameInput.TravelDown)
                open = !open;
            if (open && GameInput.CancelDown)
                open = false;
        }

        void OnGUI()
        {
            // Corner shortcut always available on campus scenes.
            string scene = SceneManager.GetActiveScene().name;
            bool campus = scene.StartsWith("Campus_") || scene == "Intro_Story";
            if (!campus && !open) return;

            var study = FindAnyObjectByType<StudyTerminalUI>();
            if (study != null && study.IsOpen) return;

            if (GUI.Button(new Rect(Screen.width - 168f, 18f, 150f, 34f), open ? "Close Travel [T]" : "Quick Travel [T]"))
                open = !open;

            if (!open) return;

            const float w = 280f, h = 340f;
            GUILayout.BeginArea(new Rect(Screen.width - w - 18f, 58f, w, h));
            GUILayout.BeginVertical("box");
            GUILayout.Label("Quick Travel");
            GUILayout.Label("Skip the run — drop at a campus landmark.");
            GUILayout.Space(4);
            foreach (var d in Spots)
            {
                if (GUILayout.Button(d.label, GUILayout.Height(30)))
                    Warp(d);
            }
            GUILayout.Space(4);
            if (GUILayout.Button("Residential College Hub", GUILayout.Height(28)))
            {
                open = false;
                var hub = FindAnyObjectByType<ResidentialCollegeHub>();
                if (hub != null) hub.ReturnToHub();
                else SceneManager.LoadScene("RC_Hub");
            }
            GUILayout.Label("Esc closes");
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        static void Warp(Dest d)
        {
            var kc = Object.FindAnyObjectByType<KryptonController>();
            if (kc == null) return;
            Vector3 p = d.pos;
            if (RealGround.TrySample(p, false, out float y))
                p.y = y + 0.15f;
            else
                p.y = Mathf.Max(0.5f, p.y);
            kc.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, d.yaw, 0f));
            var cc = kc.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
                kc.transform.position = p;
                cc.enabled = true;
            }
            MissionManager.Instance?.ShowBanner("QUICK TRAVEL", d.label, 1.6f, new Color(0.35f, 0.95f, 1f));
        }
    }
}
