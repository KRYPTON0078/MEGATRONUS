var st = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.StudyTerminalUI>();
var quiz = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.QuizUI>();
if (st == null || quiz == null) return "missing st=" + (st != null) + " quiz=" + (quiz != null);
var log = new System.Text.StringBuilder();
System.Func<bool, int> run = (alternate) =>
{
    int answered = 0;
    for (int i = 0; i < 80 && quiz.IsOpen; i++)
    {
        var q = quiz.CurrentQuestion;
        if (q == null) { quiz.Continue(); continue; }
        bool right = !alternate || answered % 2 == 0;
        if (q.IsNumeric) quiz.AnswerNumeric(right ? q.answer.ToString(System.Globalization.CultureInfo.InvariantCulture) : "-987654");
        else quiz.AnswerOption(right ? q.CorrectOption : (q.CorrectOption + 1) % 4);
        answered++;
    }
    return answered;
};
st.Open();
st.SelectCourse("EMEN3010");
st.StartMock();
log.Append("mock timed=" + quiz.IsTimed + " answered=" + run(true));
int due = Cypher.Study.StudyProgress.DueCount("EMEN3010");
log.Append(" due=" + due);
st.StartReview();
log.Append(" review answered=" + run(false));
log.Append(" dueAfter=" + Cypher.Study.StudyProgress.DueCount("EMEN3010"));
var c = Cypher.Study.QuizBank.Get("EMEN3010");
log.Append(" mastery=" + Cypher.Study.StudyProgress.Mastery(c, null).ToString("0.000"));
log.Append(" bank=" + (Cypher.Systems.EssenceWallet.Instance == null ? -1 : Cypher.Systems.EssenceWallet.Instance.Banked));
st.SelectCourse("EMEN3010");
return log.ToString();
