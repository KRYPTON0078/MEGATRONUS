var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
if (kc == null) return "no player";
var f = typeof(Cypher.Systems.MissionTrigger).GetField("kind", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
foreach (var t in UnityEngine.Object.FindObjectsByType<Cypher.Systems.MissionTrigger>(FindObjectsSortMode.None))
{
    if (f.GetValue(t).ToString() != "Enroll") continue;
    var cc = kc.GetComponent<CharacterController>();
    cc.enabled = false;
    kc.transform.position = t.transform.position + Vector3.up * 0.3f;
    cc.enabled = true;
    return "at enroll " + t.transform.position;
}
return "no enroll trigger";
