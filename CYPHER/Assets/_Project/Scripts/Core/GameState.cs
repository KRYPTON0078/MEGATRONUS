using UnityEngine;

namespace Cypher.Core
{
    /// <summary>
    /// Global play-state for MEGATRONUS. Hub picks Day or Night; dawn is a cutscene only.
    /// </summary>
    public enum PlayPeriod
    {
        Hub = 0,
        Day = 1,
        Night = 2,
        DawnCutscene = 3
    }

    public class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }

        [SerializeField] PlayPeriod currentPeriod = PlayPeriod.Hub;
        [SerializeField] int calendarDay = 1;

        public PlayPeriod CurrentPeriod => currentPeriod;
        public int CalendarDay => calendarDay;

        public event System.Action<PlayPeriod> PeriodChanged;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void SetPeriod(PlayPeriod period)
        {
            if (currentPeriod == period)
                return;

            currentPeriod = period;
            PeriodChanged?.Invoke(currentPeriod);
            Debug.Log($"[MEGATRONUS] Period â†’ {currentPeriod} (Day {calendarDay})");
        }

        public void AdvanceCalendarDay()
        {
            calendarDay++;
            Debug.Log($"[MEGATRONUS] Calendar â†’ Day {calendarDay}");
        }
    }
}
