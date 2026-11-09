var pages = UnityEngine.Object.FindObjectsByType<Cypher.Combat.PageProjectile>(FindObjectsSortMode.None).Length;
var hp = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.PlayerHealth>();
var boss = System.Linq.Enumerable.FirstOrDefault(UnityEngine.Object.FindObjectsByType<Cypher.Combat.MonsterBrain>(FindObjectsSortMode.None), m => m.IsBoss);
return "pages in flight=" + pages + " playerHp=" + (hp != null ? hp.CurrentHp.ToString("F0") : "-") + " boss=" + (boss == null ? "-" : boss.Phase + "/" + (boss.HpFraction * 100f).ToString("F0") + "%");
