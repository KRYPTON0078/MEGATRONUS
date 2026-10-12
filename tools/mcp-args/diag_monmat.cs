var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "Swarmer", "SwarmerB", "Brute", "Leaper", "Warden" })
{
    var p = Resources.Load<GameObject>("Monsters/" + n);
    if (p == null) { sb.Append(n + " missing\n"); continue; }
    foreach (var r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        foreach (var m in r.sharedMaterials)
        {
            if (m == null) { sb.Append(n + " null mat\n"); continue; }
            var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            var main = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            sb.Append(n + " " + m.name + " shader=" + m.shader.name + " base=" + (tex != null ? tex.name : "none") + " main=" + (main != null ? main.name : "none") + " color=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-") + "\n");
        }
}
foreach (var dir in new[] { "Parasite", "Mutant", "Warrok", "Maw", "Zombiegirl" })
{
    var guids = UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art/Characters/Monsters/" + dir });
    sb.Append(dir + " textures=" + guids.Length + "\n");
}
return sb.ToString();
