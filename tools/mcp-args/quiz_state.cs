var quiz = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.QuizUI>();
if (quiz == null) return "no quiz";
var q = quiz.CurrentQuestion;
return "open=" + quiz.IsOpen + " picker=" + quiz.InPicker + " feedback=" + quiz.InFeedback + " q=" + (q == null ? "-" : q.id) + " timeScale=" + Time.timeScale;
