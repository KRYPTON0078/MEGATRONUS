var hub = UnityEngine.Object.FindAnyObjectByType<Cypher.Core.ResidentialCollegeHub>();
if (hub == null) return "no hub in " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
hub.SelectDayMode();
return "day requested";
