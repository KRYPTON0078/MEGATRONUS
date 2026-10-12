var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "Speed", "Locomotion", "LocoRate", "Jump", "Attack", "Combo", "AttackHeavy", "Dodge", "Hit", "Die", "ActRate", "Combat", "Grounded", "IsGrounded", "MoveX", "MoveY", "Turn", "Forward" })
    if (Animator.StringToHash(n) == 1080829965) sb.Append("match=" + n + " ");
foreach (var path in new[] { "Assets/_Project/Scenes/RC_Hub.unity", "Assets/_Project/Scenes/Intro_Story.unity", "Assets/_Project/Scenes/Campus_Day.unity", "Assets/_Project/Scenes/Campus_Night.unity" })
{
    var text = System.IO.File.ReadAllText(path);
    int missing = 0;
    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32})"))
        if (string.IsNullOrEmpty(UnityEditor.AssetDatabase.GUIDToAssetPath(m.Groups[1].Value))) missing++;
    sb.Append(System.IO.Path.GetFileNameWithoutExtension(path) + " missing=" + missing + " ");
}
return sb.ToString();
