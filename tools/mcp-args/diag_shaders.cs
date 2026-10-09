var sb = new System.Text.StringBuilder();
foreach (var name in new[] { "MEGATRONUS/Skin", "MEGATRONUS/Eye", "MEGATRONUS/Hair" })
{
    var s = UnityEngine.Shader.Find(name);
    if (s == null) { sb.AppendLine(name + ": NOT FOUND"); continue; }
    var msgs = UnityEditor.ShaderUtil.GetShaderMessages(s);
    sb.AppendLine(name + ": supported=" + s.isSupported + " passes=" + s.passCount + " messages=" + msgs.Length);
    foreach (var m in msgs) sb.AppendLine("   " + m.severity + " L" + m.line + " " + m.message + " (" + m.platform + ")");
}
foreach (var m in typeof(UnityEngine.Rendering.Universal.UniversalAdditionalCameraData).GetMembers())
    if (m.Name.ToLower().Contains("taa") || m.Name.ToLower().Contains("temporal")) sb.AppendLine("cam member: " + m.MemberType + " " + m.Name);
return sb.ToString();
