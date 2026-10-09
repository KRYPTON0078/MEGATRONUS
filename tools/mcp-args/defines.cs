var nbt = UnityEditor.Build.NamedBuildTarget.Standalone;
var defs = UnityEditor.PlayerSettings.GetScriptingDefineSymbols(nbt);
var cesiumType = System.Type.GetType("CesiumForUnity.Cesium3DTileset, CesiumRuntime");
var count = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
var roots = new System.Text.StringBuilder();
foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) roots.Append(r.name + "(" + r.activeSelf + ") ");
return "defines=[" + defs + "] cesiumType=" + (cesiumType != null) + " transforms=" + count + " roots=" + roots;
