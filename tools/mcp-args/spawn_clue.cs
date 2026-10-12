var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
var mm = Cypher.Systems.MissionManager.Instance;
if (kc == null || mm == null) return "player=" + (kc != null) + " mm=" + (mm != null);
mm.SetStep(Cypher.Systems.Ch1Step.CluePickup);
Cypher.Systems.CluePickup.Spawn(kc.transform.position + kc.transform.forward * 6f + Vector3.up * 1f);
return "clue spawned, step=" + mm.Step;
