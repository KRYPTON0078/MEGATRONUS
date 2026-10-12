var sb = new System.Text.StringBuilder();
sb.Append("playing=" + Application.isPlaying + " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "\n");
foreach (var mb in UnityEngine.Object.FindObjectsByType<Cypher.Systems.MissionManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    sb.Append("MissionManager on " + mb.gameObject.name + " scene=" + mb.gameObject.scene.name + " active=" + mb.isActiveAndEnabled + "\n");
foreach (var b in UnityEngine.Object.FindObjectsByType<Cypher.Core.CypherBootstrap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    sb.Append("Bootstrap on " + b.gameObject.name + " scene=" + b.gameObject.scene.name + " comps=");
    foreach (var c in b.GetComponents<Component>()) sb.Append(c.GetType().Name + ",");
    sb.Append("\n");
}
return sb.ToString();
