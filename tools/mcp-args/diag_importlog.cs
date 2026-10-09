const string p = "Assets/_Project/Art/Characters/Krypton/Krypton_Body.fbx";
var sb = new System.Text.StringBuilder();
foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p))
{
    var log = a as UnityEditor.AssetImporters.ImportLog;
    if (log == null) continue;
    foreach (var e in log.logEntries) sb.Append(e.flags + ": " + e.message + "\n");
}
var meta = System.IO.File.ReadAllLines(p + ".meta");
foreach (var l in meta)
    if (l.Contains("nim") || l.Contains("take") || l.Contains("Take")) sb.Append("META " + l.Trim() + "\n");
return sb.ToString();
