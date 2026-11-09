#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Cypher.Systems;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Ships a Windows player under the gitignored CYPHER/Builds/ folder.
    /// Injects the Cesium ion token from UserSettings for the build only, then restores
    /// the blank committed shape of CesiumTokenConfig so the secret never lands in source control.
    /// </summary>
    public static class WindowsPlayerBuild
    {
        const string OutDir = "Builds/Windows";
        const string ExeName = "MEGATRONUS.exe";
        const string LocalTokenPath = "UserSettings/CesiumIonToken.txt";
        const string ConfigPath = "Assets/_Project/Resources/CesiumTokenConfig.asset";

        [MenuItem("MEGATRONUS/Build Windows", priority = 80)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Build Windows", "Stop Play Mode before building.", "OK");
                return;
            }

            var cfg = CesiumCampusSetup.GetOrCreateConfig();
            string previousToken = cfg != null ? (cfg.ionAccessToken ?? "") : "";
            string previousGoogle = cfg != null ? (cfg.googleMapsApiKey ?? "") : "";
            bool previousUse = cfg == null || cfg.useRealCampus;

            try
            {
                InjectCredentials(cfg);
                AssetDatabase.SaveAssets();

                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string outPath = Path.Combine(projectRoot, OutDir);
                Directory.CreateDirectory(outPath);
                string exe = Path.Combine(outPath, ExeName);

                var sceneList = new System.Collections.Generic.List<string>();
                foreach (var s in EditorBuildSettings.scenes)
                    if (s.enabled && !string.IsNullOrEmpty(s.path))
                        sceneList.Add(s.path);
                if (sceneList.Count == 0)
                {
                    EditorUtility.DisplayDialog("Build Windows", "No scenes in File > Build Settings.", "OK");
                    return;
                }

                var opts = new BuildPlayerOptions
                {
                    scenes = sceneList.ToArray(),
                    locationPathName = exe,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                };

                var report = BuildPipeline.BuildPlayer(opts);
                bool ok = report.summary.result == BuildResult.Succeeded;
                string msg = ok
                    ? $"Windows build OK → {exe}\nSize: {report.summary.totalSize / (1024 * 1024)} MB\nTime: {report.summary.totalTime.TotalSeconds:F0}s"
                    : $"Build failed: {report.summary.result}\nErrors: {report.summary.totalErrors}";
                MegatronusNotify.Done(msg);
                if (!ok)
                    Debug.LogError("[MEGATRONUS] " + msg);
            }
            finally
            {
                // Leave the editor config blank (gitignored asset), then re-seed from UserSettings
                // so Play Mode still streams the real campus after the build.
                if (cfg != null)
                {
                    cfg.ionAccessToken = "";
                    cfg.googleMapsApiKey = "";
                    cfg.useRealCampus = previousUse;
                    EditorUtility.SetDirty(cfg);
                    AssetDatabase.SaveAssets();
                }
                ReseedFromUserSettings(cfg, previousToken, previousGoogle, previousUse);
            }
        }

        static void InjectCredentials(CesiumTokenConfig cfg)
        {
            if (cfg == null) return;
            if (File.Exists(LocalTokenPath))
            {
                string token = File.ReadAllText(LocalTokenPath).Trim();
                if (!string.IsNullOrEmpty(token))
                {
                    cfg.ionAccessToken = token;
                    cfg.useRealCampus = true;
                    EditorUtility.SetDirty(cfg);
                    Debug.Log("[MEGATRONUS] Cesium ion token injected for Windows build (not logged).");
                }
            }
            if (string.IsNullOrWhiteSpace(cfg.ionAccessToken) && string.IsNullOrWhiteSpace(cfg.googleMapsApiKey))
                Debug.LogWarning("[MEGATRONUS] No Cesium/Google credential for the build - player will fall back to procedural campus.");
        }

        static void ReseedFromUserSettings(CesiumTokenConfig cfg, string prevToken, string prevGoogle, bool prevUse)
        {
            if (cfg == null) return;
            if (File.Exists(LocalTokenPath))
            {
                string token = File.ReadAllText(LocalTokenPath).Trim();
                if (!string.IsNullOrEmpty(token))
                {
                    cfg.ionAccessToken = token;
                    cfg.useRealCampus = true;
                    EditorUtility.SetDirty(cfg);
                    AssetDatabase.SaveAssets();
                    return;
                }
            }
            // Fall back to whatever the editor had before the build.
            cfg.ionAccessToken = prevToken;
            cfg.googleMapsApiKey = prevGoogle;
            cfg.useRealCampus = prevUse;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
