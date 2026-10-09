var sb = new System.Text.StringBuilder();
foreach (var o in UnityEngine.Object.FindObjectsByType<CesiumForUnity.CesiumPolygonRasterOverlay>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    var sc = o.polygons[0].GetComponent<UnityEngine.Splines.SplineContainer>();
    for (int i = 0; i < sc.Spline.Count; i++) sb.AppendLine("knot " + i + " " + sc.Spline[i].Position);
    o.Refresh();
    sb.AppendLine("refreshed " + o.name);
}
return sb.ToString();
