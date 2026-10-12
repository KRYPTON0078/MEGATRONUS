var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "Beam", "Rain", "Panel", "GroundMist" })
{
    var go = UnityEngine.GameObject.Find(n);
    if (go == null) { sb.Append(n + "=missing\n"); continue; }
    var r = go.GetComponent<UnityEngine.Renderer>();
    var m = r != null ? r.sharedMaterial : null;
    if (m == null) { sb.Append(n + " no material\n"); continue; }
    sb.Append(n + " shader=" + (m.shader != null ? m.shader.name : "null") + " supported=" + (m.shader != null && m.shader.isSupported) + " queue=" + m.renderQueue
        + " src=" + (m.HasProperty("_SrcBlend") ? m.GetFloat("_SrcBlend").ToString() : "-")
        + " dst=" + (m.HasProperty("_DstBlend") ? m.GetFloat("_DstBlend").ToString() : "-")
        + " zw=" + (m.HasProperty("_ZWrite") ? m.GetFloat("_ZWrite").ToString() : "-")
        + " kw=" + string.Join(",", m.shaderKeywords)
        + " color=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-") + "\n");
}
return sb.ToString();
