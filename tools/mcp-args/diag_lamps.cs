var lamps = UnityEngine.Object.FindObjectsByType<Cypher.Systems.UmStreetLamp>(UnityEngine.FindObjectsSortMode.None);
int featured = 0, lit = 0;
foreach (var l in lamps) { if (l.featured) featured++; if (l.GetComponentInChildren<UnityEngine.Light>() != null) lit++; }
var campus = Cypher.Systems.UmOsmCampus.Instance;
var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
return "lamps=" + lamps.Length + " featured=" + featured + " lit=" + lit + " campusNight=" + (campus != null && campus.night) + " pipeline=" + (urp != null ? urp.name : "none");
