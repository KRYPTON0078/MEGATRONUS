var bot = UnityEngine.Object.FindAnyObjectByType<Cypher.Dev.AutoBrawler>();
if (bot == null) return "no bot";
UnityEngine.Object.Destroy(bot);
var kc = bot.GetComponent<Cypher.Player.KryptonController>();
if (kc != null) kc.SetForcedVelocity(Vector3.zero);
return "bot removed";
