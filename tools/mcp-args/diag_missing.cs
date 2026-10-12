var sb = new System.Text.StringBuilder();
var files = new System.Collections.Generic.List<string>();
files.AddRange(System.IO.Directory.GetFiles("Assets/_Project", "*.prefab", System.IO.SearchOption.AllDirectories));
files.AddRange(System.IO.Directory.GetFiles("Assets/_Project", "*.unity", System.IO.SearchOption.AllDirectories));
foreach (var path in files)
{
    var text = System.IO.File.ReadAllText(path);
    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"m_Script: \{fileID: (-?\d+), guid: ([0-9a-f]{32})"))
    {
        string p = UnityEditor.AssetDatabase.GUIDToAssetPath(m.Groups[2].Value);
        if (string.IsNullOrEmpty(p) || !System.IO.File.Exists(p))
            sb.Append(path.Replace("\\", "/") + " -> " + m.Groups[2].Value + " " + p + "\n");
    }
}
return sb.Length == 0 ? "none" : sb.ToString();
