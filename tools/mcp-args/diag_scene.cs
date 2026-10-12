var kc = UnityEngine.Object.FindAnyObjectByType<Cypher.Player.KryptonController>();
var gs = Cypher.Core.GameState.Instance;
return "scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " t=" + Time.time.ToString("F0") + " sinceLoad=" + Time.timeSinceLevelLoad.ToString("F0")
    + " period=" + (gs != null ? gs.CurrentPeriod.ToString() : "-") + " player=" + (kc != null ? kc.transform.position.ToString() + " en=" + kc.enabled : "-")
    + " dusk=" + (UnityEngine.Object.FindAnyObjectByType<Cypher.Systems.DuskTransition>() != null)
    + " rain=" + (Cypher.Systems.NightRain.Instance != null);
