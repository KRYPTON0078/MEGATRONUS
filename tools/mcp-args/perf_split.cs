var groups = new System.Collections.Generic.Dictionary<string, long>();
var counts = new System.Collections.Generic.Dictionary<string, int>();
var cam = Camera.main;
foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
{
    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
    var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
    var t = r.transform; while (t.parent != null && t.parent.parent != null) t = t.parent;
    string key = t.name;
    if (r.GetComponentInParent<CesiumForUnity.Cesium3DTileset>() != null) key = "CESIUM";
    long tri = 0; var m = mf.sharedMesh; for (int i = 0; i < m.subMeshCount; i++) tri += m.GetIndexCount(i) / 3;
    groups[key] = (groups.TryGetValue(key, out var v) ? v : 0) + tri;
    counts[key] = (counts.TryGetValue(key, out var c) ? c : 0) + 1;
}
var sb = new System.Text.StringBuilder();
var list = new System.Collections.Generic.List<string>(groups.Keys);
list.Sort((a, b) => groups[b].CompareTo(groups[a]));
for (int i = 0; i < Mathf.Min(12, list.Count); i++) sb.Append(list[i] + "=" + (groups[list[i]] / 1000) + "k/" + counts[list[i]] + " ");
if (cam) sb.Append(" far=" + cam.farClipPlane);
return sb.ToString();
