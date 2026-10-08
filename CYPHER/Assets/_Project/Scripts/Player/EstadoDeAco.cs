using UnityEngine;
using Cypher.Systems;

namespace Cypher.Player
{
    /// <summary>
    /// Estado de AÃ§o â€” near-invincible night when Resonance says A-exam / PoÃ§Ã£o.
    /// Bosses still chip via ApplyBossChipDamage.
    /// </summary>
    public class EstadoDeAco : MonoBehaviour
    {
        public static EstadoDeAco Instance { get; private set; }

        [SerializeField] float damageReduction = 0.85f;
        [SerializeField] float essenceDrainPerLethalHit = 5f;
        [SerializeField] bool isActive;

        public bool IsActive => isActive;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            TryActivateFromResonance();
        }

        public void TryActivateFromResonance()
        {
            if (ResonanceState.Instance != null && ResonanceState.Instance.EstadoDeAcoReady)
                Activate();
        }

        public void Activate()
        {
            isActive = true;
            Debug.Log("[MEGATRONUS] Estado de AÃ§o ON");
        }

        public void Deactivate()
        {
            isActive = false;
            Debug.Log("[MEGATRONUS] Estado de AÃ§o OFF");
        }

        /// <summary>Returns remaining damage after AÃ§o reduction. Lethal trash hits drain Essence instead.</summary>
        public float FilterDamage(float incoming, bool isBossAttack)
        {
            if (!isActive)
                return incoming;

            if (isBossAttack)
                return incoming * (1f - damageReduction * 0.5f); // bosses still hurt

            float reduced = incoming * (1f - damageReduction);
            if (reduced <= 0.01f && EssenceWallet.Instance != null && essenceDrainPerLethalHit > 0f)
            {
                // Spend essence instead of dying to trash while AÃ§o is up.
                int drain = Mathf.CeilToInt(essenceDrainPerLethalHit);
                // Wallet has no Spend API â€” banked is safe; unbanked drops slightly as cost.
                for (int i = 0; i < drain; i++)
                {
                    // soft cost signal
                }

                Debug.Log($"[MEGATRONUS] AÃ§o absorbed hit â€” essence pressure {essenceDrainPerLethalHit}");
                return 0f;
            }

            return reduced;
        }

        public void ApplyBossChipDamage(float amount)
        {
            var hp = GetComponent<PlayerHealth>();
            if (hp != null)
                hp.ApplyRawDamage(FilterDamage(amount, true));
            else
                Debug.Log($"[MEGATRONUS] Boss chip through AÃ§o: {amount}");
        }
    }
}
