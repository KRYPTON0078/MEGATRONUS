var mm = Cypher.Systems.MissionManager.Instance;
int killed = 0;
foreach (var m in UnityEngine.Object.FindObjectsByType<Cypher.Combat.MonsterBrain>(FindObjectsSortMode.None))
{
    if (!m.IsAlive) continue;
    m.ReceiveHit(new Cypher.Combat.HitInfo { damage = 99999f, kind = Cypher.Combat.HitKind.Knockdown, point = m.transform.position + Vector3.up, direction = m.transform.forward });
    killed++;
}
var clue = UnityEngine.Object.FindAnyObjectByType<Cypher.Systems.CluePickup>();
var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
if (clue != null && kc != null)
{
    var cc = kc.GetComponent<CharacterController>();
    cc.enabled = false;
    kc.transform.position = clue.transform.position;
    cc.enabled = true;
}
return "killed=" + killed + " step=" + (mm == null ? "-" : mm.Step.ToString()) + " clue=" + (clue != null);
