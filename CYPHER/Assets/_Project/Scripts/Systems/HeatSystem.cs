using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Night Heat 0â€“5. Heat 4+ forces a titan spawn flag (Grua-Fera path).
    /// </summary>
    public class HeatSystem : MonoBehaviour
    {
        public static HeatSystem Instance { get; private set; }

        [SerializeField] int heat;
        [SerializeField] int maxHeat = 5;
        [SerializeField] int titanForceThreshold = 4;

        public int Heat => heat;
        public bool TitanForced => heat >= titanForceThreshold;

        public event System.Action<int> HeatChanged;
        public event System.Action TitanForcedChanged;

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

        public void AddHeat(int amount = 1)
        {
            int previous = heat;
            heat = Mathf.Clamp(heat + amount, 0, maxHeat);
            if (heat == previous)
                return;

            HeatChanged?.Invoke(heat);
            if (heat >= titanForceThreshold && previous < titanForceThreshold)
                TitanForcedChanged?.Invoke();

            Debug.Log($"[MEGATRONUS] Heat â†’ {heat} (titanForced={TitanForced})");
        }

        public void ResetHeat()
        {
            heat = 0;
            HeatChanged?.Invoke(heat);
        }
    }
}
