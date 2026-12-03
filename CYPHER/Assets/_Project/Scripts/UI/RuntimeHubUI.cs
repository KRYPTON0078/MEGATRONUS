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
        StudyTerminalUI study;
        int collegeIndex;

        void Awake()
        {
            if (hub == null)
                hub = FindAnyObjectByType<ResidentialCollegeHub>();
            if (appearanceUI == null)
                appearanceUI = FindAnyObjectByType<AppearanceCreatorUI>();
            if (appearanceUI == null)
                appearanceUI = gameObject.AddComponent<AppearanceCreatorUI>();
            study = FindAnyObjectByType<StudyTerminalUI>();
            if (study == null)
                study = gameObject.AddComponent<StudyTerminalUI>();

            collegeIndex = HomeCollegePrefs.IndexOf(HomeCollegePrefs.Get());
        }

        void OnGUI()
        {
            if (!show || hub == null)
                return;
            if (appearanceUI != null && appearanceUI.IsOpen)
                return;
            if (study != null && study.IsOpen)
                return;

            const float w = 320f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.24f;

            GUILayout.BeginArea(new Rect(x, y, w, 540));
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

            var mm = MissionManager.Instance;
            int chapter = mm != null ? mm.Chapter : ChapterProgress.Current;
            GUILayout.BeginHorizontal();
            GUI.enabled = chapter > 1;
            if (GUILayout.Button("<", GUILayout.Width(36)))
                SelectChapter(chapter - 1);
            GUI.enabled = true;
            GUILayout.Label($"Chapter {chapter}: {ChapterTitle(chapter)}", GUILayout.Height(28));
            GUI.enabled = chapter < ChapterProgress.Unlocked;
            if (GUILayout.Button(chapter < ChapterProgress.LastChapter && chapter >= ChapterProgress.Unlocked ? "LOCKED" : ">",
                    GUILayout.Width(chapter < ChapterProgress.LastChapter && chapter >= ChapterProgress.Unlocked ? 64 : 36)))
                SelectChapter(chapter + 1);
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Enter DAY", GUILayout.Height(36)))
                hub.SelectDayMode();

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

            int due = Cypher.Study.StudyProgress.DueCount(null);
            if (GUILayout.Button(due > 0 ? $"Study Terminal  ({due} to review)" : "Study Terminal  (real UM courses)", GUILayout.Height(36)))
                study?.OpenNextFrame();

            if (GUILayout.Button($"Graphics: {GraphicsQuality.Current}", GUILayout.Height(28)))
                GraphicsQuality.Cycle();

            if (GUILayout.Button("Quick Travel  (T on campus)", GUILayout.Height(28)))
            {
                // Enter day first so the warp panel has somewhere to land; panel also works mid-mission.
                hub.SelectDayMode();
            }

            GUILayout.Space(6);
            GUILayout.Label("Day = campus / exam   Night = raid");
            GUILayout.Label("Map: M  |  Guns: G  |  Jump Alt/A  |  Dodge Space/B  |  Travel T");
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        static string ChapterTitle(int ch) => ch switch
        {
            1 => "The Seal",
            2 => "The Library",
            _ => "",
        };

        /// <summary>Switching chapters restarts that chapter's day mission.</summary>
        static void SelectChapter(int ch)
        {
            ch = Mathf.Clamp(ch, 1, ChapterProgress.Unlocked);
            ChapterProgress.Current = ch;
            MissionManager.EnsureExists().BeginChapter(ch);
        }
    }
}
