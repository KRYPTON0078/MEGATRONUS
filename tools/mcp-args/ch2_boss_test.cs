var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
if (kc == null) return "no player";
var log = new System.Text.StringBuilder();
foreach (var m in UnityEngine.Object.FindObjectsByType<Cypher.Combat.MonsterBrain>(FindObjectsSortMode.None))
    if (m.IsAlive) m.ReceiveHit(new Cypher.Combat.HitInfo { damage = 99999f, kind = Cypher.Combat.HitKind.Finisher, point = m.transform.position, direction = Vector3.forward });

var prefab = Resources.Load<GameObject>("Monsters/Curator");
if (prefab == null) return "no Curator prefab";
Vector3 pos = kc.transform.position + kc.transform.forward * 6f;
var boss = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.LookRotation(-kc.transform.forward)).GetComponent<Cypher.Combat.MonsterBrain>();
var arch = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Monsters/Archivist"), kc.transform.position + kc.transform.right * 10f, Quaternion.identity).GetComponent<Cypher.Combat.MonsterBrain>();
var st = typeof(Cypher.Combat.MonsterBrain).GetField("state", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
st.SetValue(boss, System.Enum.Parse(st.FieldType, "Chase"));
st.SetValue(arch, System.Enum.Parse(st.FieldType, "Chase"));

// Frontal light hit: the door should take it.
Vector3 toBoss = (boss.transform.position - kc.transform.position).normalized;
boss.ReceiveHit(new Cypher.Combat.HitInfo { damage = 40f, kind = Cypher.Combat.HitKind.Light, point = boss.transform.position + Vector3.up, direction = toBoss });
log.Append("front hp=" + (boss.HpFraction * 100f).ToString("F0") + "% shielded=" + boss.shielded);
// From behind it should hurt.
boss.ReceiveHit(new Cypher.Combat.HitInfo { damage = 40f, kind = Cypher.Combat.HitKind.Light, point = boss.transform.position + Vector3.up, direction = boss.transform.forward });
log.Append(" | back hp=" + (boss.HpFraction * 100f).ToString("F0") + "%");
// Into phase 2: shield drops.
boss.ReceiveHit(new Cypher.Combat.HitInfo { damage = 380f, kind = Cypher.Combat.HitKind.Finisher, point = boss.transform.position + Vector3.up, direction = boss.transform.forward });
st.SetValue(boss, System.Enum.Parse(st.FieldType, "Chase"));
boss.ReceiveHit(new Cypher.Combat.HitInfo { damage = 380f, kind = Cypher.Combat.HitKind.Heavy, point = boss.transform.position + Vector3.up, direction = boss.transform.forward });
log.Append(" | phase=" + boss.Phase + " hp=" + (boss.HpFraction * 100f).ToString("F0") + "% shielded=" + boss.shielded + " door=" + (GameObject.Find("DoorShield") != null));
return log.ToString();
