var sb = new System.Text.StringBuilder();
foreach (var p in new[] {
    "Assets/_Project/Art/Characters/Krypton/Anims/UAL1_Standard.fbx",
    "Assets/_Project/Art/Characters/Krypton/Anims/UAL2_Standard.fbx" })
{
    var imp = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(p);
    int clips = 0;
    foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p))
    {
        var log = a as UnityEditor.AssetImporters.ImportLog;
        if (log != null) foreach (var e in log.logEntries) sb.Append("  " + e.flags + ": " + e.message.Split('\n')[0] + " " + (e.message.Split('\n').Length > 1 ? e.message.Split('\n')[1] : "") + "\n");
        if (a is AnimationClip && !a.name.StartsWith("__preview")) clips++;
    }
    var av = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p);
    Avatar avatar = null;
    foreach (var a in av) if (a is Avatar) avatar = (Avatar)a;
    sb.Append(p + " type=" + imp.animationType + " setup=" + imp.avatarSetup + " src=" + (imp.sourceAvatar ? imp.sourceAvatar.name : "-")
        + " takes=" + imp.importedTakeInfos.Length + " clips=" + clips + " avatarValid=" + (avatar != null && avatar.isValid) + "\n");
}
return sb.ToString();
