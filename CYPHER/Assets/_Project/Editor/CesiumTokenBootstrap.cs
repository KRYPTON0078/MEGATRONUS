using System.IO;
using UnityEditor;
using UnityEngine;

namespace Cypher.EditorTools
{
    /// <summary>
    /// One-time auto-seed of the Cesium ion access token so the real UM campus enables
    /// itself with zero manual clicks. The token lives in UserSettings/CesiumIonToken.txt
    /// (git-ignored, never committed). Does nothing if a token is already stored -
    /// after that, MEGATRONUS -> Set Cesium ion Token remains the source of truth.
    /// </summary>
    public static class CesiumTokenBootstrap
    {
        const string LocalTokenPath = "UserSettings/CesiumIonToken.txt";

        [InitializeOnLoadMethod]
        static void SeedTokenOnce()
        {
            // Delay one tick so the AssetDatabase is fully ready.
            EditorApplication.delayCall += () =>
            {
                var cfg = CesiumCampusSetup.GetOrCreateConfig();
                if (cfg == null || !string.IsNullOrWhiteSpace(cfg.ionAccessToken))
                    return; // already configured - never overwrite

                if (!File.Exists(LocalTokenPath))
                    return;

                var token = File.ReadAllText(LocalTokenPath).Trim();
                if (string.IsNullOrEmpty(token))
                    return;

                cfg.ionAccessToken = token;
                cfg.useRealCampus = true;
                EditorUtility.SetDirty(cfg);
                AssetDatabase.SaveAssets();
                Debug.Log("[MEGATRONUS] Cesium ion token installed from UserSettings - real UM campus enabled.");
            };
        }
    }
}
