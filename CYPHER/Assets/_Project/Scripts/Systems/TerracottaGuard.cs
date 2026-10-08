using UnityEngine;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// Terracotta guard: HP, essence reward, stagger, and Wukong-feel hit
    /// feedback (white flash + knockback away from the player).
    /// </summary>
    public class TerracottaGuard : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHp = 50f;
        [SerializeField] float currentHp = 50f;
        [SerializeField] int essenceReward = 5;
        [SerializeField] int heatOnSight = 1;
        [SerializeField] bool staggered;
        [SerializeField] float knockbackForce = 1.4f;

        public bool IsStaggered => staggered;
        public event System.Action Died;

        Renderer[] renderers;
        float flashUntil;

        void Awake()
        {
            currentHp = maxHp;
            renderers = GetComponentsInChildren<Renderer>();
        }

        public void OnPlayerSpotted()
        {
            HeatSystem.Instance?.AddHeat(heatOnSight);
        }

        public void TakeDamage(float amount, bool heavy)
        {
            currentHp -= amount;
            if (heavy && currentHp > 0f)
                staggered = true;

            // Hit flash.
            flashUntil = Time.time + 0.12f;

            // Knockback away from the player.
            var player = FindAnyObjectByType<KryptonController>();
            if (player != null)
            {
                Vector3 away = transform.position - player.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.01f)
                    transform.position += away.normalized * (heavy ? knockbackForce * 1.6f : knockbackForce) * 0.25f;
            }

            if (currentHp <= 0f)
            {
                CombatFeel.SparkBurst(transform.position + Vector3.up, new Color(1f, 0.5f, 0.2f), 40);
                EssenceWallet.Instance?.AddUnbanked(essenceReward);
                NightFeedClout.Instance?.AddClout(2);
                Died?.Invoke();
                Destroy(gameObject);
            }
        }

        void Update()
        {
            if (renderers == null)
                return;

            bool flashing = Time.time < flashUntil;
            var block = new MaterialPropertyBlock();
            if (flashing)
            {
                block.SetColor("_EmissionColor", Color.white * 3f);
                block.SetColor("_BaseColor", Color.white);
            }
            foreach (var r in renderers)
                if (r != null)
                    r.SetPropertyBlock(flashing ? block : null);
        }
    }
}
