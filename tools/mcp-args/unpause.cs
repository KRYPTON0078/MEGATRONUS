var logEntries = typeof(UnityEditor.EditorApplication).Assembly.GetType("UnityEditor.LogEntries");
if (logEntries != null)
{
    var setFlag = logEntries.GetMethod("SetConsoleFlag", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
    if (setFlag != null) setFlag.Invoke(null, new object[] { 4, false });
}
UnityEditor.EditorApplication.isPaused = false;
Time.timeScale = Mathf.Max(Time.timeScale, 1f);
return "unpaused at frame " + Time.frameCount;
