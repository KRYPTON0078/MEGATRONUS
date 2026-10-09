using System;
using System.Reflection;
using UnityEditor;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Keeps the Unity Editor attached to the MCP for Unity HTTP server (localhost:8080) so
    /// Cursor agents can always drive the editor: enables the package's "Auto-Start on Editor
    /// Load" pref and re-runs its auto-start/connect routine after every domain reload.
    /// </summary>
    [InitializeOnLoad]
    static class McpAutoConnect
    {
        const string AutoStartPref = "MCPForUnity.AutoStartOnLoad";

        static McpAutoConnect()
        {
            if (UnityEngine.Application.isBatchMode) return;
            if (!EditorPrefs.GetBool(AutoStartPref, false))
                EditorPrefs.SetBool(AutoStartPref, true);
            EditorApplication.delayCall += TryConnect;
        }

        static void TryConnect()
        {
            var handler = Type.GetType("MCPForUnity.Editor.Services.HttpAutoStartHandler, MCPForUnity.Editor");
            var onReady = handler?.GetMethod("OnEditorReady", BindingFlags.NonPublic | BindingFlags.Static);
            try { onReady?.Invoke(null, null); }
            catch (Exception ex) { UnityEngine.Debug.LogWarning("[MEGATRONUS] MCP auto-connect failed: " + ex.Message); }
        }
    }
}
