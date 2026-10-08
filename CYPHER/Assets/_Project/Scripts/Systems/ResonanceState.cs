using UnityEngine;

namespace Cypher.Systems
{
    public enum ExamGrade
    {
        Fail = 0,
        Pass = 1,
        A = 2
    }

    /// <summary>
    /// Day â†’ night Resonance. A-exam unlocks Estado de AÃ§o; fail = Stressado (half HP).
    /// </summary>
    public class ResonanceState : MonoBehaviour
    {
        public static ResonanceState Instance { get; private set; }

        [SerializeField] ExamGrade lastExamGrade = ExamGrade.Pass;
        [SerializeField] bool stressado;
        [SerializeField] bool estadoDeAcoReady;
        [SerializeField] bool hasPocaoDeAco;
        [SerializeField] int joySocialRank;
        [SerializeField] int sportsSessions;

        public ExamGrade LastExamGrade => lastExamGrade;
        public bool Stressado => stressado;
        public bool EstadoDeAcoReady => estadoDeAcoReady;
        public bool HasPocaoDeAco => hasPocaoDeAco;
        public int JoySocialRank => joySocialRank;
        public int SportsSessions => sportsSessions;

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

        public void SetExamResult(ExamGrade grade)
        {
            lastExamGrade = grade;
            stressado = grade == ExamGrade.Fail;
            estadoDeAcoReady = grade == ExamGrade.A || (grade == ExamGrade.Pass && hasPocaoDeAco);
            Debug.Log($"[MEGATRONUS] Exam={grade} Stressado={stressado} AÃ§oReady={estadoDeAcoReady}");
        }

        public void GrantPocaoDeAco()
        {
            hasPocaoDeAco = true;
            if (lastExamGrade != ExamGrade.Fail)
                estadoDeAcoReady = true;
        }

        public void ConsumePocaoDeAco()
        {
            hasPocaoDeAco = false;
        }

        public void AddSportsSession()
        {
            sportsSessions++;
        }

        public void SetJoyRank(int rank)
        {
            joySocialRank = Mathf.Max(0, rank);
        }

        /// <summary>Max HP multiplier for the coming night.</summary>
        public float NightHpMultiplier => stressado ? 0.5f : 1f;

        public float PerfectDodgeStaminaBonus => sportsSessions * 0.05f;
    }
}
