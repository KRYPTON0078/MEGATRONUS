var sb = new System.Text.StringBuilder();
string[] names = { "CesiumForUnity.CesiumCartographicPolygon", "CesiumForUnity.CesiumPolygonRasterOverlay", "CesiumForUnity.CesiumRasterOverlay" };
foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
{
    foreach (var n in names)
    {
        var t = asm.GetType(n, false);
        if (t == null) continue;
        sb.AppendLine("== " + t.FullName + " : " + t.BaseType);
        foreach (var p in t.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
            sb.AppendLine("  prop " + p.PropertyType.Name + " " + p.Name + (p.CanWrite ? " rw" : " r"));
        foreach (var m in t.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
            if (!m.IsSpecialName) sb.AppendLine("  method " + m.Name + "(" + string.Join(",", System.Array.ConvertAll(m.GetParameters(), x => x.ParameterType.Name)) + ")");
        foreach (var a in t.GetCustomAttributes(true)) sb.AppendLine("  attr " + a.GetType().Name);
    }
}
var spl = System.Type.GetType("UnityEngine.Splines.SplineContainer, Unity.Splines");
sb.AppendLine("SplineContainer type: " + (spl != null));
return sb.ToString();
