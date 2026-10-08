using UnityEditor;
using UnityEngine;
using Cypher.Systems;

namespace Cypher.EditorTools
{
    /// <summary>
    /// MEGATRONUS menu items for the real UM campus:
    ///  - Set Cesium ion Token  (paste dialog, stored in Assets/_Project/Resources/CesiumTokenConfig.asset)
    ///  - Enable/Disable Real UM Campus toggle
    /// The token asset is a plain ScriptableObject, so this compiles without the Cesium package.
    /// </summary>
    public static class CesiumCampusSetup
    {
        const string ResourcesDir = "Assets/_Project/Resources";
        const string AssetPath = ResourcesDir + "/CesiumTokenConfig.asset";

        public static CesiumTokenConfig GetOrCreateConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<CesiumTokenConfig>(AssetPath);
            if (cfg == null)
            {
                if (!AssetDatabase.IsValidFolder(ResourcesDir))
                    AssetDatabase.CreateFolder("Assets/_Project", "Resources");
                cfg = ScriptableObject.CreateInstance<CesiumTokenConfig>();
                AssetDatabase.CreateAsset(cfg, AssetPath);
                AssetDatabase.SaveAssets();
            }
            return cfg;
        }

        [MenuItem("MEGATRONUS/Connect Cesium ion (Editor)", priority = 39)]
        public static void ConnectCesiumIonEditor()
        {
            var cfg = GetOrCreateConfig();
            Application.OpenURL("https://ion.cesium.com/signin");
            EditorUtility.DisplayDialog("Cesium ion",
                "1. Sign in at ion.cesium.com (opens in browser).\n" +
                "2. In Unity: Window → Cesium → Cesium ion → Connect / paste token.\n" +
                "3. Token in this project: " + (cfg.HasIonToken ? "SET" : "MISSING") + "\n" +
                "4. MEGATRONUS → Rebuild Playable Demo so Google 3D tiles + 10 RCs spawn.\n\n" +
                "Runtime streaming uses CesiumTokenConfig (already seeded) even if the\n" +
                "editor Assets tab still shows 'not connected'.",
                "OK");
        }

        [MenuItem("MEGATRONUS/Set Cesium ion Token", priority = 40)]
        public static void SetToken()
        {
            var cfg = GetOrCreateConfig();
            TokenWindow.Open(cfg);
        }

        [MenuItem("MEGATRONUS/Set Google Maps API Key", priority = 41)]
        public static void SetGoogleKey()
        {
            var cfg = GetOrCreateConfig();
            GoogleKeyWindow.Open(cfg);
        }

        [MenuItem("MEGATRONUS/Toggle Real UM Campus", priority = 42)]
        public static void ToggleRealCampus()
        {
            var cfg = GetOrCreateConfig();
            cfg.useRealCampus = !cfg.useRealCampus;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();

            string state = cfg.useRealCampus ? "ENABLED" : "DISABLED";
            string credNote = cfg.IsReady
                ? (cfg.HasGoogleKey
                    ? "\n\nTileset: Google Map Tiles URL (video path)."
                    : "\n\nTileset: Cesium ion asset 2275207.")
                : "\n\nNOTE: no credential yet - set an ion token OR a Google Maps API key.";
            EditorUtility.DisplayDialog("Real UM Campus",
                $"Real UM campus streaming is now {state}.{credNote}", "OK");
        }

        /// <summary>Small paste window for the ion token.</summary>
        class TokenWindow : EditorWindow
        {
            CesiumTokenConfig config;
            string token;

            public static void Open(CesiumTokenConfig cfg)
            {
                var w = GetWindow<TokenWindow>(true, "Cesium ion Token", true);
                w.config = cfg;
                w.token = cfg.ionAccessToken;
                w.minSize = new Vector2(520, 190);
                w.Show();
            }

            void OnGUI()
            {
                EditorGUILayout.HelpBox(
                    "1. Create a FREE account at https://ion.cesium.com (no credit card).\n" +
                    "2. Go to 'Access Tokens' and copy your Default token.\n" +
                    "3. Paste it below. The real University of Macau streams in on the next scene rebuild/play.",
                    MessageType.Info);

                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("ion Access Token:");
                token = EditorGUILayout.TextArea(token ?? "", GUILayout.Height(56));

                EditorGUILayout.Space(6);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Open ion.cesium.com"))
                        Application.OpenURL("https://ion.cesium.com/tokens");

                    GUI.enabled = config != null;
                    if (GUILayout.Button("Save Token", GUILayout.Height(24)))
                    {
                        config.ionAccessToken = (token ?? "").Trim();
                        config.useRealCampus = true;
                        EditorUtility.SetDirty(config);
                        AssetDatabase.SaveAssets();

                        bool cesiumInstalled = CesiumDefineManager.CesiumPresent();
                        string extra = cesiumInstalled
                            ? "Run MEGATRONUS > Rebuild Playable Demo to place the exact UM campus."
                            : "Cesium package is still installing - once Unity finishes importing it, rebuild the scenes.";
                        EditorUtility.DisplayDialog("Token Saved", "Cesium ion token saved.\n\n" + extra, "OK");
                        Close();
                    }
                    GUI.enabled = true;
                }
            }
        }

        /// <summary>Paste window for Google Maps Platform API key (video URL path).</summary>
        class GoogleKeyWindow : EditorWindow
        {
            CesiumTokenConfig config;
            string key;

            public static void Open(CesiumTokenConfig cfg)
            {
                var w = GetWindow<GoogleKeyWindow>(true, "Google Maps API Key", true);
                w.config = cfg;
                w.key = cfg.googleMapsApiKey;
                w.minSize = new Vector2(520, 210);
                w.Show();
            }

            void OnGUI()
            {
                EditorGUILayout.HelpBox(
                    "Optional video path (same as YouTube Cesium + Google 3D Tiles setup):\n" +
                    "1. Google Cloud Console -> create API key.\n" +
                    "2. Enable Map Tiles API (and Aerial View if offered).\n" +
                    "3. Paste the key below. Tileset will use:\n" +
                    "   https://tile.googleapis.com/v1/3dtiles/root.json?key=...\n\n" +
                    "Leave empty to keep using Cesium ion asset 2275207 (same Google mesh).",
                    MessageType.Info);

                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("Google Maps API Key:");
                key = EditorGUILayout.TextArea(key ?? "", GUILayout.Height(40));

                EditorGUILayout.Space(6);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Open Google Cloud Console"))
                        Application.OpenURL("https://console.cloud.google.com/google/maps-apis/credentials");

                    GUI.enabled = config != null;
                    if (GUILayout.Button("Save Key", GUILayout.Height(24)))
                    {
                        config.googleMapsApiKey = (key ?? "").Trim();
                        config.useRealCampus = true;
                        EditorUtility.SetDirty(config);
                        AssetDatabase.SaveAssets();
                        EditorUtility.DisplayDialog("Key Saved",
                            string.IsNullOrEmpty(config.googleMapsApiKey)
                                ? "Google key cleared. Rebuild will use Cesium ion if a token is set."
                                : "Google Maps API key saved. Rebuild Playable Demo to use the URL tileset path.",
                            "OK");
                        Close();
                    }
                    GUI.enabled = true;
                }
            }
        }
    }
}
