var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
if (kc == null) return "no player";
var bot = kc.GetComponent<Cypher.Dev.AutoBrawler>();
if (bot == null) bot = kc.gameObject.AddComponent<Cypher.Dev.AutoBrawler>();
bot.godMode = true;
return "bot on " + kc.name;
