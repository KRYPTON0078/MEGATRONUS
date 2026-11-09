var sb = new System.Text.StringBuilder();
sb.Append("fps~" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0"));
sb.Append(" batches=" + UnityEditor.UnityStats.batches + " setpass=" + UnityEditor.UnityStats.setPassCalls);
sb.Append(" tris=" + (UnityEditor.UnityStats.triangles / 1000) + "k shadowCasters=" + UnityEditor.UnityStats.shadowCasters);
sb.Append(" renderMs=" + (UnityEditor.UnityStats.renderTime * 1000f).ToString("F1") + " frameMs=" + (UnityEditor.UnityStats.frameTime * 1000f).ToString("F1"));
var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
int point = 0, shadowed = 0;
foreach (var l in lights) { if (!l.isActiveAndEnabled) continue; if (l.type != LightType.Directional) point++; if (l.shadows != LightShadows.None) shadowed++; }
sb.Append(" lights=" + point + " shadowedLights=" + shadowed);
var ps = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
int particles = 0; foreach (var p in ps) particles += p.particleCount;
sb.Append(" particles=" + particles + " in " + ps.Length + " systems");
var rs = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
int casting = 0; foreach (var r in rs) if (r.enabled && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) casting++;
sb.Append(" meshRenderers=" + rs.Length + " casting=" + casting);
var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
if (urp != null) sb.Append(" urp: scale=" + urp.renderScale + " shadowDist=" + urp.shadowDistance + " msaa=" + urp.msaaSampleCount + " addLights=" + urp.maxAdditionalLightsCount + " shadowRes=" + urp.mainLightShadowmapResolution);
sb.Append(" vsync=" + QualitySettings.vSyncCount + " target=" + Application.targetFrameRate + " q=" + QualitySettings.names[QualitySettings.GetQualityLevel()]);
return sb.ToString();
