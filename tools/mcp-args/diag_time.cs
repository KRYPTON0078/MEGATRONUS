var l = GameObject.Find("Lightning");
var monsters = UnityEngine.Object.FindObjectsByType<Cypher.Combat.MonsterBrain>(FindObjectsSortMode.None);
var sb = new System.Text.StringBuilder();
sb.Append("frame=" + Time.frameCount + " t=" + Time.time.ToString("F1") + " scale=" + Time.timeScale + " paused=" + UnityEditor.EditorApplication.isPaused
    + " lightning=" + (l != null ? l.GetComponent<Light>().intensity.ToString("F2") : "none") + " monsters=" + monsters.Length);
foreach (var m in monsters) sb.Append(" | " + m.name + " alive=" + m.IsAlive + " pos=" + m.transform.position);
var sun = RenderSettings.sun;
sb.Append(" sun=" + (sun != null ? sun.name + ":" + sun.intensity.ToString("F2") : "none") + " ambient=" + RenderSettings.ambientMode + " " + RenderSettings.ambientLight + " sky=" + RenderSettings.ambientSkyColor + " fog=" + RenderSettings.fog + " " + RenderSettings.fogColor + " d=" + RenderSettings.fogDensity);
return sb.ToString();
