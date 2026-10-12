var sb = new System.Text.StringBuilder();
var quiz = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.QuizUI>();
sb.Append("quiz=" + (quiz != null ? quiz.IsOpen.ToString() : "none"));
var pm = UnityEngine.Object.FindAnyObjectByType<Cypher.UI.PhotoMode>();
if (pm != null) sb.Append(" photo=" + typeof(Cypher.UI.PhotoMode).GetField("active", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(pm));
sb.Append(" scale=" + Time.timeScale);
var dusk = UnityEngine.Object.FindAnyObjectByType<Cypher.Systems.DuskTransition>();
sb.Append(" dusk=" + (dusk != null));
foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) sb.Append(" | canvas " + c.name + " en=" + c.enabled);
foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
{
    var ns = mb.GetType().Namespace;
    if (ns != null && ns.StartsWith("Cypher.UI")) sb.Append(" | " + mb.GetType().Name + (mb.enabled ? "" : "(off)"));
}
return sb.ToString();
