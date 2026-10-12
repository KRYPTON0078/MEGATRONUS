var mm = Cypher.Systems.MissionManager.Instance;
var monsters = UnityEngine.Object.FindObjectsByType<Cypher.Combat.MonsterBrain>(FindObjectsSortMode.None);
var hp = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.PlayerHealth>();
var sb = new System.Text.StringBuilder();
sb.Append("t=" + Time.time.ToString("F0") + " fps~" + (1f / Mathf.Max(0.001f, Time.smoothDeltaTime)).ToString("F0") + " step=" + (mm != null ? mm.Step.ToString() : "-") + " hp=" + (hp != null ? hp.CurrentHp.ToString("F0") : "-") + " paused=" + UnityEditor.EditorApplication.isPaused + " monsters=" + monsters.Length);
foreach (var m in monsters) sb.Append(" | " + m.name.Replace("(Clone)", "") + " " + (m.HpFraction * 100f).ToString("F0") + "%" + (m.IsAlive ? "" : " dead"));
return sb.ToString();
