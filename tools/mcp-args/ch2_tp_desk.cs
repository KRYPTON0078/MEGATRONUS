var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
if (kc == null) return "no player";
var desk = GameObject.Find("Ch2_Trigger_LibraryDesk");
if (desk == null) return "no desk trigger";
var cc = kc.GetComponent<CharacterController>();
cc.enabled = false;
kc.transform.position = desk.transform.position + Vector3.up * 0.3f;
cc.enabled = true;
return "at library desk " + desk.transform.position.ToString("F1");
