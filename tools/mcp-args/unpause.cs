UnityEditor.EditorApplication.isPaused = false;
Time.timeScale = Mathf.Max(Time.timeScale, 1f);
return "unpaused at frame " + Time.frameCount;
