var hub = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.RuntimeHubUI>();
var st = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.StudyTerminalUI>();
if (st == null) return "no StudyTerminalUI";
st.OpenNextFrame();
return "study open queued; courses=" + Cypher.Study.QuizBank.Courses.Count;
