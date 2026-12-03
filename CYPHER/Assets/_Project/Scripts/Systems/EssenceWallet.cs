using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// EssÃªncia Espiritual wallet. Unbanked is lost on downed; BankAll at RC hub.
    /// </summary>
    public class EssenceWallet : MonoBehaviour
    {
        public static EssenceWallet Instance { get; private set; }

        [SerializeField] int unbanked;
        [SerializeField] int banked;
        [SerializeField] int essenceCap = 100;

        public int Unbanked => unbanked;
        public int Banked => banked;
        public int EssenceCap => essenceCap;

        public event System.Action<int, int> Changed;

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

        public void AddUnbanked(int amount)
        {
            if (amount <= 0)
                return;

            unbanked = Mathf.Min(unbanked + amount, essenceCap);
            Changed?.Invoke(unbanked, banked);
        }

        /// <summary>Study rewards go straight to the bank: they are earned safely, not on the street.</summary>
        public void AddBanked(int amount)
        {
            if (amount <= 0)
                return;
            banked += amount;
            Changed?.Invoke(unbanked, banked);
        }

        public void BankAll()
        {
            banked += unbanked;
            unbanked = 0;
            Changed?.Invoke(unbanked, banked);
            Debug.Log($"[MEGATRONUS] Banked Essence. Total banked={banked}");
        }

        /// <summary>Spend banked Essência (gun shop / upgrades). Returns false if broke.</summary>
        public bool TrySpendBanked(int amount)
        {
            if (amount <= 0) return true;
            if (banked < amount) return false;
            banked -= amount;
            Changed?.Invoke(unbanked, banked);
            return true;
        }

        public void LoseUnbankedOnDown()
        {
            unbanked = 0;
            Changed?.Invoke(unbanked, banked);
            Debug.Log("[MEGATRONUS] Lost unbanked Essence (downed).");
        }

        public void RaiseCap(int extra)
        {
            essenceCap += Mathf.Max(0, extra);
        }
    }
}
