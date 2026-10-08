using UnityEditor;
using UnityEngine;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Non-blocking completion messages for MEGATRONUS menus. Modal dialogs would stall
    /// menu items invoked by agents through MCP (execute_menu_item waits for the main thread).
    /// </summary>
    public static class MegatronusNotify
    {
        public static void Done(string message)
        {
            Debug.Log("[MEGATRONUS] " + message);
            var view = SceneView.lastActiveSceneView;
            if (view != null)
                view.ShowNotification(new GUIContent(message.Split('\n')[0]), 4f);
        }
    }
}
