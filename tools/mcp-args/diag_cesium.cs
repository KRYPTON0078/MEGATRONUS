var sb = new System.Text.StringBuilder();
var cfg = Cypher.Systems.CesiumTokenConfig.LoadOrNull();
sb.AppendLine("scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " playing=" + Application.isPlaying);
sb.AppendLine("cfg=" + (cfg != null) + " ready=" + (cfg != null && cfg.IsReady) + " ion=" + (cfg != null && cfg.HasIonToken) + " google=" + (cfg != null && cfg.HasGoogleKey) + " useReal=" + (cfg != null && cfg.useRealCampus));
sb.AppendLine("RealCampusActive=" + Cypher.Systems.CampusWorldSwitch.RealCampusActive + " reach=" + Application.internetReachability);
foreach (var ts in UnityEngine.Object.FindObjectsByType<CesiumForUnity.Cesium3DTileset>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    sb.AppendLine("tileset " + ts.name + " activeInHierarchy=" + ts.gameObject.activeInHierarchy + " src=" + ts.tilesetSource + " asset=" + ts.ionAssetID + " sse=" + ts.maximumScreenSpaceError + " progress=" + ts.ComputeLoadProgress() + " children=" + ts.transform.childCount);
}
foreach (var g in UnityEngine.Object.FindObjectsByType<CesiumForUnity.CesiumGeoreference>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    sb.AppendLine("georef " + g.name + " lat=" + g.latitude + " lon=" + g.longitude + " h=" + g.height + " pos=" + g.transform.position + " rot=" + g.transform.eulerAngles);
}
var p = GameObject.FindWithTag("Player");
sb.AppendLine("player=" + (p ? p.transform.position.ToString() : "none"));
sb.AppendLine("groundLocked=" + Cypher.Systems.CesiumGroundCalibrator.GroundLocked);
foreach (var s in UnityEngine.Object.FindObjectsByType<Cypher.Systems.SnapToRealGround>(FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    sb.AppendLine("snap " + s.name + " " + s.surface + " pos=" + s.transform.position);
}
var cam = Camera.main;
sb.AppendLine("cam=" + (cam ? cam.transform.position + " far=" + cam.farClipPlane : "none"));
return sb.ToString();
