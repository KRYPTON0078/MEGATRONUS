// Args via env MEGA_Q: Low|Medium|High
var name = System.Environment.GetEnvironmentVariable("MEGA_Q") ?? "Medium";
var tier = (Cypher.Systems.GraphicsQuality.Tier)System.Enum.Parse(typeof(Cypher.Systems.GraphicsQuality.Tier), name);
Cypher.Systems.GraphicsQuality.Set(tier);
var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
return "tier=" + Cypher.Systems.GraphicsQuality.Current
    + " scale=" + (urp != null ? urp.renderScale.ToString("F2") : "?")
    + " shadowDist=" + (urp != null ? urp.shadowDistance.ToString("F0") : "?")
    + " lights=" + (urp != null ? urp.maxAdditionalLightsCount.ToString() : "?")
    + " rain=" + Cypher.Systems.GraphicsQuality.RainScale.ToString("F2")
    + " sseDay=" + Cypher.Systems.GraphicsQuality.CesiumSseDay;
