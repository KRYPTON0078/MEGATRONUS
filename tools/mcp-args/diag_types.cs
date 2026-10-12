var asm = System.AppDomain.CurrentDomain.GetAssemblies();
var sb = new System.Text.StringBuilder();
sb.Append("compiling=" + UnityEditor.EditorApplication.isCompiling + " playing=" + UnityEditor.EditorApplication.isPlaying + "\n");
foreach (var n in new[] { "Cypher.Systems.NightRain", "Cypher.Systems.NightDressing", "Cypher.Combat.MonsterBrain", "Cypher.Combat.ClipTimingTable", "Cypher.EditorTools.MonsterBuilder", "Cypher.Player.KryptonCombat" })
{
    System.Type t = null;
    foreach (var a in asm) { t = a.GetType(n); if (t != null) break; }
    sb.Append(n + "=" + (t != null) + "\n");
}
var mx = UnityEditor.AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Characters/Krypton/Anims/Mixamo", "Assets/_Project/Art/Characters/Monsters" });
sb.Append("imported models=" + mx.Length);
return sb.ToString();
