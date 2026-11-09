var mm = Cypher.Systems.MissionManager.Instance;
if (mm == null) return "no mm";
var dd = Cypher.Story.DialogueDirector.Instance;
var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
string where = kc == null ? "-" : kc.transform.position.ToString("F0");
string target = mm.HasTarget ? mm.TargetPos.ToString("F0") : "-";
return "ch=" + mm.Chapter + " step=" + mm.Step + " obj='" + mm.ObjectiveText + "' talking=" + (dd != null && dd.IsPlaying)
    + " studied=" + mm.StudiedForQuiz + " player=" + where + " target=" + target + " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
