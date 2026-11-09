using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Chapter exam gate. Pass = story continues. A = Estado de Aco that night.
    /// Fail = retry + Stressado (does not skip the Selo). Thresholds come from the chapter's QuizRules.
    /// </summary>
    public class ExamManager : MonoBehaviour
    {
        [SerializeField] int totalQuestions = 5;
        [SerializeField] int minimumToPass = 3;
        [SerializeField] int minimumForA = 5;

        int correctAnswers;

        public int TotalQuestions => totalQuestions;
        public int MinimumToPass => minimumToPass;
        public int CorrectAnswers => correctAnswers;

        public void Configure(int total, int pass, int gradeA)
        {
            totalQuestions = total;
            minimumToPass = pass;
            minimumForA = gradeA;
        }

        public void ResetExam()
        {
            correctAnswers = 0;
        }

        public void AnswerCorrectly()
        {
            correctAnswers++;
        }

        public void AnswerWrong()
        {
        }

        public ExamGrade FinalizeExam()
        {
            ExamGrade grade;
            if (correctAnswers >= minimumForA)
                grade = ExamGrade.A;
            else if (correctAnswers >= minimumToPass)
                grade = ExamGrade.Pass;
            else
                grade = ExamGrade.Fail;

            if (ResonanceState.Instance != null)
                ResonanceState.Instance.SetExamResult(grade);
            else
                Debug.LogWarning("[MEGATRONUS] Exam finished but no ResonanceState.");

            Debug.Log($"[MEGATRONUS] Exam result: {grade} ({correctAnswers}/{totalQuestions})");
            return grade;
        }
    }
}
