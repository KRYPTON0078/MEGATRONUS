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

        public void CompleteQuiz(ExamGrade grade)
        {
            string sub = grade switch
            {
                ExamGrade.A => "Grade A - Estado de Aco primed for tonight. NIGHT unlocked (press H for the RC hub).",
                ExamGrade.Pass => "Passed. NIGHT unlocked - return to the RC hub (press H).",
                _ => "Failed... but the night does not wait. NIGHT unlocked (press H)."
            };
            ShowBanner("MISSION COMPLETED", sub, 6f, new Color(0.3f, 1f, 0.6f));
            SetStep(Ch1Step.NightUnlocked);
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
            Ch1Step.Enroll => "Enroll in Engineering - Admissions Office (N6)",
            Ch1Step.Study => "Study for the quiz - Central Library",
            Ch1Step.Quiz => "Take the engineering quiz - FST (E11)",
            Ch1Step.NightUnlocked => "Return to the RC hub (H) and enter the NIGHT",
            Ch1Step.HuntWaves => "Defeat the awakened guards",
            Ch1Step.HuntBoss => "SLAY THE GRUA-FERA",
            Ch1Step.CluePickup => "Collect the glowing verse fragment",
            Ch1Step.PartOneComplete => "Chapter 1 - Part 1 complete",
            _ => ""
        };
    }
}
