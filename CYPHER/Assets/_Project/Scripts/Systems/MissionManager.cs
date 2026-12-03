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
        [SerializeField] int chapter = 1;

        public Ch1Step Step => step;
        /// <summary>Chapter being played; every chapter reuses the same step machine.</summary>
        public int Chapter => chapter;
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

        /// <summary>Starts the saved chapter unless it is already in progress.</summary>
        public void BeginPartOne() => BeginChapter(Cypher.Core.ChapterProgress.Current);

        public void BeginChapter(int ch)
        {
            if (ch == chapter && step != Ch1Step.None && step != Ch1Step.PartOneComplete)
                return;
            chapter = ch;
            studiedForQuiz = false;
            step = Ch1Step.None;
            SetStep(Ch1Step.Enroll);
        }

        /// <summary>Chapter finished: unlock and select the next one.</summary>
        public void CompleteChapter()
        {
            SetStep(Ch1Step.PartOneComplete);
            ClearTarget();
            if (chapter < Cypher.Core.ChapterProgress.LastChapter)
            {
                Cypher.Core.ChapterProgress.Unlock(chapter + 1);
                Cypher.Core.ChapterProgress.Current = chapter + 1;
            }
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
        public bool CompleteQuiz(ExamGrade grade, int correct, int total, int passAt)
        {
            if (grade == ExamGrade.Fail)
            {
                ShowBanner("VERSE REJECTED", $"{correct}/{total} - you need {passAt}. Press [E] at the desk to retake.", 5f,
                    new Color(1f, 0.35f, 0.35f));
                Cypher.Story.DialogueDirector.Say("quiz_fail", phoneCall: true);
                return false;
            }

            string sub = grade == ExamGrade.A
                ? $"Grade A - {correct}/{total}. Estado de Aco primed for tonight."
                : $"Passed {correct}/{total}. The Selo has read you.";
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

        public string ObjectiveText => chapter == 2 ? Chapter2Objective : step switch
        {
            Ch1Step.Enroll => "Enter N6 Registry - join the queue and enroll",
            Ch1Step.Study => "Head to Wu Yee Sun Library (E2) - Zhang Xian is calling",
            Ch1Step.Quiz => "Sit any UM Moodle course quiz - Library study room",
            Ch1Step.NightUnlocked => "Nightfall unlocked - open Night from the hub",
            Ch1Step.HuntWaves => "Hold the fountain plaza - first night combat",
            Ch1Step.HuntBoss => "Bring down the Warden - GRUA-FERA",
            Ch1Step.CluePickup => "Pick up the page the Warden dropped",
            Ch1Step.PartOneComplete => "Chapter 1 complete - crew member unlocked",
            _ => ""
        };

        string Chapter2Objective => step switch
        {
            Ch1Step.Enroll => "Ask about Daniel's overdue loan - Wu Yee Sun Library (E2)",
            Ch1Step.Study => "Study room 3-17 - Zhang Xian is calling",
            Ch1Step.Quiz => "Answer the study room - Library (E2)",
            Ch1Step.NightUnlocked => "Nightfall at the Library",
            Ch1Step.HuntWaves => "Hold the lawn east of the Library",
            Ch1Step.HuntBoss => "Bring down the Curator",
            Ch1Step.CluePickup => "Take Volume Zero",
            Ch1Step.PartOneComplete => "Chapter 2 complete",
            _ => ""
        };

        public string QuizPrompt => chapter == 2
            ? "[E / A] Answer the study room (Chapter 2 exam)"
            : "[E / A] Pick a UM Moodle course and sit the quiz";
    }
}
