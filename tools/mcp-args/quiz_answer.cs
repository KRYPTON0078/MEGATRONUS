var quiz = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.QuizUI>();
if (quiz == null) return "no quiz";
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var T = typeof(Cypher.UI.QuizUI);
if (!quiz.IsOpen)
{
    quiz.Open();
    return "opened=" + quiz.IsOpen;
}
int feedback = (int)T.GetField("feedbackFor", flags).GetValue(quiz);
if (feedback >= 0) return "waiting feedback";
var picked = (System.Collections.Generic.List<int>)T.GetField("picked", flags).GetValue(quiz);
int current = (int)T.GetField("current", flags).GetValue(quiz);
var bank = (System.Array)T.GetField("Bank", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var q = bank.GetValue(picked[current]);
int correct = (int)q.GetType().GetField("Correct").GetValue(q);
T.GetMethod("Answer", flags).Invoke(quiz, new object[] { correct });
return "answered q" + (current + 1) + " with " + correct;
