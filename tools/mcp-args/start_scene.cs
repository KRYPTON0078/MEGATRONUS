var s = UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene;
if (s == null)
{
    s = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>("Assets/_Project/Scenes/Intro_Story.unity");
    UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = s;
}
UnityEditor.AssetDatabase.SaveAssets();
return "playModeStartScene=" + (s != null ? UnityEditor.AssetDatabase.GetAssetPath(s) : "none") + " dirtyScenes=" + UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty;
