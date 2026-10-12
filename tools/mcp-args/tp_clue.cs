var clue = UnityEngine.Object.FindAnyObjectByType<Cypher.Systems.CluePickup>();
var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
if (clue == null || kc == null) return "clue=" + (clue != null) + " player=" + (kc != null);
var cc = kc.GetComponent<CharacterController>();
cc.enabled = false;
kc.transform.position = clue.transform.position + Vector3.up * 0.2f;
cc.enabled = true;
return "on clue " + clue.transform.position;
