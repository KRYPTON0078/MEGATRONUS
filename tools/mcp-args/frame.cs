return "frame=" + Time.frameCount + " time=" + Time.time.ToString("F2") + " paused=" + UnityEditor.EditorApplication.isPaused
    + " runInBackground=" + UnityEditor.PlayerSettings.runInBackground + " appRunInBg=" + Application.runInBackground;
