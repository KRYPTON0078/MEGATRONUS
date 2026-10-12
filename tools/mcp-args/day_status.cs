var mm = Cypher.Systems.MissionManager.Instance;
var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
var sb = new System.Text.StringBuilder();
sb.Append("scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " step=" + (mm != null ? mm.Step.ToString() : "-") + " t=" + Time.time.ToString("F0") + " scale=" + Time.timeScale + " paused=" + UnityEditor.EditorApplication.isPaused);
var dd = Cypher.Story.DialogueDirector.Instance;
sb.Append(" talking=" + (dd != null && dd.IsPlaying));
foreach (var t in UnityEngine.Object.FindObjectsByType<Cypher.Systems.MissionTrigger>(FindObjectsSortMode.None))
{
    var kind = typeof(Cypher.Systems.MissionTrigger).GetField("kind", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(t);
    float d = kc != null ? Vector3.Distance(new Vector3(kc.transform.position.x, 0, kc.transform.position.z), new Vector3(t.transform.position.x, 0, t.transform.position.z)) : -1f;
    sb.Append(" | " + kind + " " + d.ToString("F0") + "m");
}
return sb.ToString();
