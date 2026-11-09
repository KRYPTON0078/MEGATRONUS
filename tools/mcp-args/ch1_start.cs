Cypher.Systems.ChapterProgress.Current = 1;
var mm = Cypher.Systems.MissionManager.EnsureExists();
mm.BeginChapter(1);
UnityEngine.SceneManagement.SceneManager.LoadScene("Campus_Day");
return "chapter=1 day loading";
