var quiz = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.QuizUI>();
if (quiz == null) return "no quiz";
if (!quiz.IsOpen)
{
    quiz.Open();
    return "opened picker=" + quiz.InPicker;
}
if (quiz.InPicker)
{
    quiz.StartStory("*");
    return "started random course";
}
if (quiz.InFeedback)
{
    quiz.Continue();
    return "continued";
}
var q = quiz.CurrentQuestion;
if (q == null) return "no question";
if (q.IsNumeric) quiz.AnswerNumeric(q.answer.ToString(System.Globalization.CultureInfo.InvariantCulture));
else quiz.AnswerOption(q.CorrectOption);
return "answered " + q.id + " (" + q.type + ")";
