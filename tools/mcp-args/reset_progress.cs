UnityEngine.PlayerPrefs.DeleteKey("megatronus_chapter_unlocked");
UnityEngine.PlayerPrefs.DeleteKey("megatronus_chapter_current");
UnityEngine.PlayerPrefs.DeleteKey("megatronus_graphics_quality");
UnityEngine.PlayerPrefs.Save();
var path = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "study_progress.json");
bool studyDeleted = false;
if (System.IO.File.Exists(path)) { System.IO.File.Delete(path); studyDeleted = true; }
return "prefs cleared; studyDeleted=" + studyDeleted
    + " chapterCurrent=" + Cypher.Core.ChapterProgress.Current
    + " unlocked=" + Cypher.Core.ChapterProgress.Unlocked;
