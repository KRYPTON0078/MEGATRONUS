var le = typeof(UnityEditor.EditorApplication).Assembly.GetType("UnityEditor.LogEntries");
var prop = le.GetProperty("consoleFlags", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
int before = (int)prop.GetValue(null);
var setFlag = le.GetMethod("SetConsoleFlag", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
setFlag.Invoke(null, new object[] { 4, false });
int after = (int)prop.GetValue(null);
var flagsType = typeof(UnityEditor.EditorApplication).Assembly.GetType("UnityEditor.ConsoleWindow+ConsoleFlags");
string names = flagsType != null ? string.Join(",", System.Enum.GetNames(flagsType)) + " / " + string.Join(",", (int[])System.Enum.GetValues(flagsType)) : "n/a";
return "before=" + before + " after=" + after + " flags=" + names;
