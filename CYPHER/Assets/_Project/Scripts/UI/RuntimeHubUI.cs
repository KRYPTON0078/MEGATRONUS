using UnityEngine;
using Cypher.Core;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// Immediate-mode hub UI so Play Mode works without Canvas wiring.
    /// Day / Night / Bank / Appearance / Home College.
    /// </summary>
    public class RuntimeHubUI : MonoBehaviour
    {
        [SerializeField] ResidentialCollegeHub hub;
        [SerializeField] AppearanceCreatorUI appearanceUI;
        [SerializeField] bool show = true;
        int collegeIndex;

        void Awake()
        {
            if (hub == null)
                hub = FindAnyObjectByType<ResidentialCollegeHub>();
            if (appearanceUI == null)
                appearanceUI = FindAnyObjectByType<AppearanceCreatorUI>();
            if (appearanceUI == null)
                appearanceUI = gameObject.AddComponent<AppearanceCreatorUI>();

            collegeIndex = HomeCollegePrefs.IndexOf(HomeCollegePrefs.Get());
        }

        void OnGUI()
        {
            if (!show || hub == null)
                return;
            if (appearanceUI != null && appearanceUI.IsOpen)
                return;

            const float w = 320f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.28f;

            GUILayout.BeginArea(new Rect(x, y, w, 340));
            GUILayout.BeginVertical("box");
            GUILayout.Label("MEGATRONUS - Residential College");
            GUILayout.Label("Home: " + HomeCollegePrefs.Get());
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(36)))
            {
                collegeIndex = (collegeIndex + HomeCollegePrefs.UndergraduateColleges.Length - 1)
                    % HomeCollegePrefs.UndergraduateColleges.Length;
                HomeCollegePrefs.Set(HomeCollegePrefs.UndergraduateColleges[collegeIndex]);
            }
            GUILayout.Label(HomeCollegePrefs.UndergraduateColleges[collegeIndex], GUILayout.Height(28));
            if (GUILayout.Button(">", GUILayout.Width(36)))
            {
                collegeIndex = (collegeIndex + 1) % HomeCollegePrefs.UndergraduateColleges.Length;
                HomeCollegePrefs.Set(HomeCollegePrefs.UndergraduateColleges[collegeIndex]);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);

            if (GUILayout.Button("Enter DAY", GUILayout.Height(36)))
                hub.SelectDayMode();

            var mm = MissionManager.Instance;
            bool nightLocked = mm != null && !mm.NightUnlocked;
            if (nightLocked)
            {
                GUI.enabled = false;
                GUILayout.Button("Enter NIGHT  [LOCKED - finish the day mission]", GUILayout.Height(36));
                GUI.enabled = true;
            }
            else
            {
                var prevBg = GUI.backgroundColor;
                if (mm != null && mm.Step == Ch1Step.NightUnlocked)
                    GUI.backgroundColor = Color.Lerp(Color.white, new Color(1f, 0.2f, 0.6f),
                        (Mathf.Sin(Time.unscaledTime * 5f) + 1f) * 0.5f);
                if (GUILayout.Button("Enter NIGHT", GUILayout.Height(36)))
                    hub.SelectNightMode();
                GUI.backgroundColor = prevBg;
            }

            if (GUILayout.Button("Bank Essencia", GUILayout.Height(28)))
                hub.BankEssence();

            if (GUILayout.Button("Appearance", GUILayout.Height(32)))
                appearanceUI?.Toggle();

            GUILayout.Space(6);
            GUILayout.Label("Day = campus / exam   Night = raid");
            GUILayout.Label("WASD turns you  |  Cam follows  |  Jump: Alt  |  Dodge: Space");
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
