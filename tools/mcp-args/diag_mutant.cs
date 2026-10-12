var sb = new System.Text.StringBuilder();
foreach (var p in new[] { "Mutant/Mutant_idle", "Mutant/Mutant_walk", "Warrok/Warrok_idle", "Maw/Maw_idle" })
{
    string path = "Assets/_Project/Art/Characters/Monsters/" + p + ".fbx";
    var imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.ModelImporter;
    var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
    UnityEngine.Avatar av = null; int smr = 0;
    foreach (var o in all) { if (o is UnityEngine.Avatar) av = (UnityEngine.Avatar)o; if (o is UnityEngine.SkinnedMeshRenderer) smr++; }
    long size = new System.IO.FileInfo(path).Length;
    sb.Append(p + " size=" + size + " type=" + (imp != null ? imp.animationType.ToString() : "null") + " avatar=" + (av != null) + " human=" + (av != null && av.isHuman) + " valid=" + (av != null && av.isValid) + " smr=" + smr + " src=" + (imp != null ? imp.avatarSetup.ToString() : "") + "\n");
}
return sb.ToString();
