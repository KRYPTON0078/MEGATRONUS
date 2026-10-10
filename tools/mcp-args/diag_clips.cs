var sb = new System.Text.StringBuilder();
foreach (var path in new[] { "Assets/_Project/Art/Characters/Krypton/Anims/UAL1_Standard.fbx", "Assets/_Project/Art/Characters/Krypton/Anims/UAL2_Standard.fbx" })
{
    sb.Append(System.IO.Path.GetFileNameWithoutExtension(path)).Append(": ");
    foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
    {
        var c = o as AnimationClip;
        if (c != null && !c.name.StartsWith("__preview")) sb.Append(c.name).Append('(').Append(c.length.ToString("F1")).Append(") ");
    }
    sb.Append(" || ");
}
return sb.ToString();
