var sb = new System.Text.StringBuilder();
foreach (var raw in System.IO.Directory.GetFiles("Assets/_Project/Art/Characters/Krypton", "*.fbx", System.IO.SearchOption.AllDirectories))
{
    var p = raw.Replace('\\', '/');
    var imp = UnityEditor.AssetImporter.GetAtPath(p) as UnityEditor.ModelImporter;
    long size = new System.IO.FileInfo(p).Length;
    sb.Append(System.IO.Path.GetFileName(p) + " " + (size / 1024) + "KB takes=" + imp.importedTakeInfos.Length
        + " default=" + imp.defaultClipAnimations.Length + " clips=" + imp.clipAnimations.Length
        + " avatarSetup=" + imp.avatarSetup + " src=" + (imp.sourceAvatar != null ? imp.sourceAvatar.name : "-") + "\n");
    foreach (var t in imp.importedTakeInfos) sb.Append("   take " + t.name + " " + (t.stopTime - t.startTime).ToString("F2") + "s\n");
}
return sb.ToString();
