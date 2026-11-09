using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.Systems;

namespace Cypher.Core
{
    /// <summary>
    /// Residential College hub (NFS Heat garage). Choose Day / Night, bank Essence.
    /// Attach to a UI canvas in RC_Hub; hook buttons to the public methods.
    /// </summary>
    public class ResidentialCollegeHub : MonoBehaviour
    {
        [SerializeField] string daySceneName = "Campus_Day";
        [SerializeField] string nightSceneName = "Campus_Night";
        [SerializeField] bool loadScenes = true;

        public void SelectDayMode()
        {
            EnsureGameState();
            GameState.Instance.SetPeriod(PlayPeriod.Day);
            // Skipping the intro (or starting at the hub) must still start the chapter.
            MissionManager.Instance?.BeginPartOne();

            var dayNight = FindAnyObjectByType<DayNightController>();
            dayNight?.Apply(PlayPeriod.Day);

            if (loadScenes && !string.IsNullOrEmpty(daySceneName))
                SceneManager.LoadScene(daySceneName, LoadSceneMode.Single);
            else
                Debug.Log("[MEGATRONUS] Hub â†’ DAY (same scene)");
        }

        public void SelectNightMode()
        {
            var mm = MissionManager.Instance;
            if (mm != null && !mm.NightUnlocked)
            {
                mm.ShowBanner("NIGHT LOCKED",
                    mm.Chapter == 2
                        ? "Finish the day mission first: the Library loan desk, then pass study room 3-17."
                        : "Finish the day mission first: enroll, study, and pass the FST quiz.",
                    3.5f, new Color(1f, 0.5f, 0.3f));
                return;
            }

            EnsureGameState();
            GameState.Instance.SetPeriod(PlayPeriod.Night);

            var dayNight = FindAnyObjectByType<DayNightController>();
            dayNight?.Apply(PlayPeriod.Night);

            if (loadScenes && !string.IsNullOrEmpty(nightSceneName))
                SceneManager.LoadScene(nightSceneName, LoadSceneMode.Single);
            else
                Debug.Log("[MEGATRONUS] Hub â†’ NIGHT (same scene)");
        }

        public void BankEssence()
        {
            var wallet = EssenceWallet.Instance;
            if (wallet == null)
            {
                Debug.LogWarning("[MEGATRONUS] No EssenceWallet in scene.");
                return;
            }

            wallet.BankAll();
        }

        public void ReturnToHub()
        {
            EnsureGameState();
            GameState.Instance.SetPeriod(PlayPeriod.Hub);
            SceneManager.LoadScene("RC_Hub", LoadSceneMode.Single);
        }

        static void EnsureGameState()
        {
            if (GameState.Instance != null)
                return;

            var go = new GameObject("GameState");
            go.AddComponent<GameState>();
        }
    }
}
