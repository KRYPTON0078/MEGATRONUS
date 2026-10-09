var sb = new System.Text.StringBuilder();
var ctrl = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/_Project/Art/Characters/Krypton/KryptonAnimator.controller");
foreach (var c in ctrl.animationClips)
    sb.Append(c.name + " @" + UnityEditor.AssetDatabase.GetAssetPath(c) + " len=" + c.length.ToString("F2") + " avgSpeed=" + c.averageSpeed.magnitude.ToString("F2") + " loop=" + c.isLooping + " human=" + c.humanMotion + "\n");
foreach (var raw in System.IO.Directory.GetFiles("Assets/_Project/Art/Characters/Krypton", "*.fbx", System.IO.SearchOption.AllDirectories))
{
    var p = raw.Replace('\\', '/');
    var imp = UnityEditor.AssetImporter.GetAtPath(p) as UnityEditor.ModelImporter;
    sb.Append("FBX " + p + " type=" + (imp != null ? imp.animationType.ToString() : "?") + " importAnim=" + (imp != null && imp.importAnimation) + ": ");
    foreach (var a in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p))
    {
        var c = a as AnimationClip;
        if (c != null && !c.name.StartsWith("__preview"))
            sb.Append(c.name + "(" + c.averageSpeed.magnitude.ToString("F2") + (c.isLooping ? ",L" : "") + ") ");
    }
    sb.Append("\n");
}
return sb.ToString();
