Cypher.Core.ChapterProgress.Unlock(2);
Cypher.Core.ChapterProgress.Current = 2;
var mm = Cypher.Systems.MissionManager.EnsureExists();
mm.BeginChapter(2);
if (Cypher.Core.GameState.Instance == null) new GameObject("GameState").AddComponent<Cypher.Core.GameState>();
Cypher.Core.GameState.Instance.SetPeriod(Cypher.Core.PlayPeriod.Day);
UnityEngine.SceneManagement.SceneManager.LoadScene("Campus_Day");
return "chapter=" + mm.Chapter + " step=" + mm.Step;
