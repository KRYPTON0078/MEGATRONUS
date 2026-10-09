using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Keeps the CESIUM_UNITY scripting define in sync with the actual presence of the
    /// Cesium for Unity package. This lets every Cesium-touching script be wrapped in
    /// #if CESIUM_UNITY so the project always compiles, even while the ~500 MB package
    /// is still downloading (or if the download fails offline).
    /// </summary>
    [InitializeOnLoad]
    public static class CesiumDefineManager
    {
        public const string Define = "CESIUM_UNITY";

        static CesiumDefineManager()
        {
            // Delay so the package manager / assemblies are settled.
            EditorApplication.delayCall += Sync;
        }

        public static bool CesiumPresent()
        {
            // The runtime assembly name has changed across Cesium releases ("CesiumForUnity" in 1.25),
            // so look the core type up in every loaded assembly.
            return AppDomain.CurrentDomain.GetAssemblies()
                .Any(a => a.GetType("CesiumForUnity.Cesium3DTileset", false) != null);
        }

        public static void Sync()
        {
            bool present = CesiumPresent();
            var target = NamedBuildTarget.FromBuildTargetGroup(
                BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget));

            PlayerSettings.GetScriptingDefineSymbols(target, out string[] existing);
            var defines = new List<string>(existing ?? Array.Empty<string>());
            bool has = defines.Contains(Define);

            if (present && !has)
            {
                defines.Add(Define);
                PlayerSettings.SetScriptingDefineSymbols(target, defines.ToArray());
                Debug.Log("[MEGATRONUS] Cesium for Unity detected -> CESIUM_UNITY define enabled. Recompiling...");
            }
            else if (!present && has)
            {
                defines.Remove(Define);
                PlayerSettings.SetScriptingDefineSymbols(target, defines.ToArray());
                Debug.Log("[MEGATRONUS] Cesium for Unity not found -> CESIUM_UNITY define removed (procedural campus only).");
            }
        }
    }
}
