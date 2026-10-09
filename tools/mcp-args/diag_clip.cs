var sb = new System.Text.StringBuilder();
foreach (var o in UnityEngine.Object.FindObjectsByType<CesiumForUnity.CesiumPolygonRasterOverlay>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    sb.AppendLine("overlay on " + o.name + " enabled=" + o.enabled + " active=" + o.gameObject.activeInHierarchy + " polygons=" + (o.polygons == null ? -1 : o.polygons.Count) + " exclude=" + o.excludeSelectedTiles + " invert=" + o.invertSelection + " key=" + o.materialKey);
    if (o.polygons != null)
        foreach (var p in o.polygons)
        {
            if (p == null) { sb.AppendLine("  polygon NULL"); continue; }
            var sc = p.GetComponent<UnityEngine.Splines.SplineContainer>();
            var anchor = p.GetComponent<CesiumForUnity.CesiumGlobeAnchor>();
            sb.AppendLine("  polygon " + p.name + " active=" + p.isActiveAndEnabled + " splines=" + (sc != null ? sc.Splines.Count : -1) + " knots=" + (sc != null ? sc.Spline.Count : -1) + " closed=" + (sc != null && sc.Spline.Closed) + " llh=" + (anchor != null ? anchor.longitudeLatitudeHeight.ToString() : "none") + " pos=" + p.transform.position);
        }
}
foreach (var ts in UnityEngine.Object.FindObjectsByType<CesiumForUnity.Cesium3DTileset>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    sb.AppendLine("tileset " + ts.name + " material=" + (ts.opaqueMaterial != null ? ts.opaqueMaterial.name : "default") + " physics=" + ts.createPhysicsMeshes);
}
return sb.ToString();
