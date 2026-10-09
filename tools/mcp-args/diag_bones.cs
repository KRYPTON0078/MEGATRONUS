var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Krypton/Krypton_Body.fbx");
var sb = new System.Text.StringBuilder();
System.Action<Transform, string> walk = null;
walk = (t, ind) =>
{
    sb.Append(ind + t.name + " lp=" + t.localPosition.ToString("F3") + " lr=" + t.localEulerAngles.ToString("F0") + " ls=" + t.localScale.ToString("F2") + "\n");
    foreach (Transform c in t) walk(c, ind + "  ");
};
walk(go.transform, "");
return sb.ToString();
