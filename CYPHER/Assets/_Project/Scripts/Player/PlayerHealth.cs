using UnityEngine;
using Cypher.Systems;

namespace Cypher.Player
{
    /// <summary>
    /// Simple HP for Krypton. Integrates Estado de AÃ§o filtering and extract-on-down.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHp = 120f;
        [SerializeField] float currentHp = 120f;

        public float CurrentHp => currentHp;
        public float MaxHp => maxHp;
        public bool IsDead { get; private set; }

        void Start()
        {
            float mult = ResonanceState.Instance != null ? ResonanceState.Instance.NightHpMultiplier : 1f;
            maxHp = 120f * mult;
            currentHp = maxHp;
        }

        public void TakeDamage(float amount, bool heavy)
        {
            if (IsDead)
                return;

            bool boss = heavy; // reuse flag for boss chip path when needed
            float filtered = EstadoDeAco.Instance != null
                ? EstadoDeAco.Instance.FilterDamage(amount, boss)
                : amount;

            currentHp = Mathf.Max(0f, currentHp - filtered);
            if (currentHp <= 0f)
                Die();
        }

        public void ApplyRawDamage(float amount)
        {
            TakeDamage(amount, true);
        }

        void Die()
        {
            IsDead = true;
            EssenceWallet.Instance?.LoseUnbankedOnDown();
            Debug.Log("[MEGATRONUS] Krypton downed â€” lost unbanked Essence. Returning to hub.");
            var hub = FindAnyObjectByType<Cypher.Core.ResidentialCollegeHub>();
            if (hub != null)
                hub.ReturnToHub();
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene("RC_Hub");
        }
    }
}
