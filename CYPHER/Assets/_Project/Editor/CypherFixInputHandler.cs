#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Cypher.EditorTools
{
    /// <summary>
    /// Keeps Active Input Handling on Both (2) so Input System package never sees -1.
    /// </summary>
    [InitializeOnLoad]
    public static class CypherFixInputHandler
    {
        static CypherFixInputHandler()
        {
            EditorApplication.delayCall += FixOnce;
        }

        static void FixOnce()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0)
                return;

            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null)
                return;

            if (prop.intValue < 0 || prop.intValue > 2)
            {
                prop.intValue = 2; // Both (old + new Input System)
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[MEGATRONUS] Fixed activeInputHandler â†’ Both (2)");
            }
        }
    }
}
#endif
