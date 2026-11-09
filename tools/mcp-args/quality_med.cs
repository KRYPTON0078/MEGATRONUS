Cypher.Systems.GraphicsQuality.Set(Cypher.Systems.GraphicsQuality.Tier.Medium);
var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
return "tier=" + Cypher.Systems.GraphicsQuality.Current + " scale=" + urp.renderScale + " shadow=" + urp.shadowDistance + " lights=" + urp.maxAdditionalLightsCount;
