using UnityEngine;

namespace Cypher.Systems
{
    public enum Ch1Step
    {
        None = 0,
        Enroll = 1,
        Study = 2,
        Quiz = 3,
        NightUnlocked = 4,
        HuntWaves = 5,
        HuntBoss = 6,
        CluePickup = 7,
        PartOneComplete = 8
    }

    /// <summary>
    /// Chapter 1 Part 1 mission flow:
    /// Enroll -> Study -> Quiz -> Night unlocked -> Hunt waves -> Grua-Fera ->
    /// Clue -> Zhang Xian unlocked -> Part 1 complete.
    /// Survives scene loads; drives the ObjectiveHud.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        [SerializeField] Ch1Step step = Ch1Step.None;
        [SerializeField] bool studiedForQuiz;

        public Ch1Step Step => step;
        public bool StudiedForQuiz => studiedForQuiz;
        public bool NightUnlocked => step >= Ch1Step.NightUnlocked;

        public event System.Action<Ch1Step> StepChanged;

        // Objective marker target (registered by triggers / director each frame).
        public bool HasTarget { get; private set; }
        public Vector3 TargetPos { get; private set; }

        // Banner (drawn by ObjectiveHud).
        public string BannerText { get; private set; }
        public string BannerSub { get; private set; }
        public float BannerUntil { get; private set; }
        public Color BannerColor { get; private set; } = Color.white;

        public static MissionManager EnsureExists()
        {
            if (Instance != null)
                return Instance;
            var go = new GameObject("MissionManager");
            return go.AddComponent<MissionManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // Statics are wiped by a recompile during Play while this object survives.
        void OnEnable()
        {
            if (Instance == null)
                Instance = this;
        }

        public void BeginPartOne()
        {
            if (step == Ch1Step.None)
                SetStep(Ch1Step.Enroll);
        }

        public void SetStep(Ch1Step s)
        {
            if (step == s)
                return;
            step = s;
            HasTarget = false;
            StepChanged?.Invoke(step);
            Debug.Log($"[MEGATRONUS] Mission step -> {step}");
        }

        public void MarkStudied()
        {
            studiedForQuiz = true;
        }

        /// <summary>Zhang Xian's walk-and-talk call between N6 and E11; finishing it is the quiz "study".</summary>
        public void StartStudyCall()
        {
            Cypher.Story.DialogueDirector.Say("call", () =>
            {
                MarkStudied();
                if (step <= Ch1Step.Quiz)
                    ShowBanner("TRAPS MARKED", "Zhang Xian will strike out one wrong answer per question.", 3.5f,
                        new Color(1f, 0.4f, 0.85f));
            }, phoneCall: true);
        }

        /// <summary>Applies a quiz result. A fail keeps the Quiz step (retake); a pass starts nightfall.</summary>
        public bool CompleteQuiz(ExamGrade grade)
        {
            if (grade == ExamGrade.Fail)
            {
                ShowBanner("VERSE REJECTED", "Under 3/5. Press [E] at the desk to retake the quiz.", 5f,
                    new Color(1f, 0.35f, 0.35f));
                Cypher.Story.DialogueDirector.Say("quiz_fail", phoneCall: true);
                return false;
            }

            string sub = grade == ExamGrade.A
                ? "Grade A - 5/5. Estado de Aco primed for tonight."
                : "Passed. The Selo has read you.";
            ShowBanner("VERSE ACCEPTED", sub, 5f, new Color(0.3f, 1f, 0.6f));
            SetStep(Ch1Step.NightUnlocked);
            Cypher.Story.DialogueDirector.Say("quiz_pass", () => DuskTransition.Begin(), phoneCall: true);
            return true;
        }

        public void SetTarget(Vector3 worldPos)
        {
            HasTarget = true;
            TargetPos = worldPos;
        }

        public void ClearTarget()
        {
            HasTarget = false;
        }

        public void ShowBanner(string text, string sub, float seconds, Color color)
        {
            BannerText = text;
            BannerSub = sub;
            BannerUntil = Time.unscaledTime + seconds;
            BannerColor = color;
        }

        public string ObjectiveText => step switch
        {
            Ch1Step.Enroll => "Enroll at the Registry - Admissions Office (N6)",
            Ch1Step.Study => "Walk to FST (E11) - Zhang Xian is calling",
            Ch1Step.Quiz => "Take the engineering quiz - FST (E11)",
            Ch1Step.NightUnlocked => "Nightfall",
            Ch1Step.HuntWaves => "Hold the fountain plaza",
            Ch1Step.HuntBoss => "Bring down the Warden - GRUA-FERA",
            Ch1Step.CluePickup => "Pick up the page the Warden dropped",
            Ch1Step.PartOneComplete => "Chapter 1 - Part 1 complete",
            _ => ""
        };
    }
}
