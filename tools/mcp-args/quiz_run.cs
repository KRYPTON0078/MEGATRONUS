var quiz = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.QuizUI>();
if (quiz == null) return "no quiz";
var log = new System.Text.StringBuilder();
if (!quiz.IsOpen) quiz.Open();
for (int i = 0; i < 40 && quiz.IsOpen; i++)
{
    if (quiz.InPicker) { quiz.StartStory("*"); log.Append("start;"); continue; }
    var q = quiz.CurrentQuestion;
    if (q != null)
    {
        if (q.IsNumeric) quiz.AnswerNumeric(q.answer.ToString(System.Globalization.CultureInfo.InvariantCulture));
        else quiz.AnswerOption(q.CorrectOption);
        log.Append(q.id).Append(';');
        continue;
    }
    quiz.Continue();
}
var mm = Cypher.Systems.MissionManager.Instance;
return log + " closed=" + !quiz.IsOpen + " step=" + (mm == null ? "-" : mm.ObjectiveText);
