using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// NightFeed clout stub — cosmetic / Heat nudge only (no backend).
    /// </summary>
    public class NightFeedClout : MonoBehaviour
    {
        public static NightFeedClout Instance { get; private set; }

        [SerializeField] int clout;

        public int Clout => clout;
        public event System.Action<int> CloutChanged;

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

        public void AddClout(int amount)
        {
            if (amount <= 0)
                return;

            clout += amount;
            CloutChanged?.Invoke(clout);

            // Fame draws terracotta — nudge Heat when clout milestones hit.
            if (clout % 50 == 0 && HeatSystem.Instance != null)
                HeatSystem.Instance.AddHeat(1);
        }
    }
}
