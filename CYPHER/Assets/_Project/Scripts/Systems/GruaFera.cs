using System.Collections;
using UnityEngine;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// Chapter 1 titan boss. Passive until forced by Heat or by the night hunt.
    /// When hunting: slow chase + telegraphed ground slam. Every chunk of damage
    /// staggers it (takes double damage while staggered - the Wukong opening).
    /// </summary>
    public class GruaFera : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHp = 500f;
        [SerializeField] float currentHp = 500f;
        [SerializeField] bool active;

        [Header("Boss behavior")]
        [SerializeField] float moveSpeed = 3.2f;
        [SerializeField] float slamRange = 7f;
        [SerializeField] float slamRadius = 5.5f;
        [SerializeField] float slamDamage = 25f;
        [SerializeField] float slamCooldown = 3.5f;
        [SerializeField] float telegraphSeconds = 0.9f;
        [SerializeField] float staggerThreshold = 120f;
        [SerializeField] float staggerSeconds = 2.5f;

        public event System.Action Died;
        public float HpFraction => currentHp / maxHp;
        public bool IsHunting => active;

        Transform player;
        float nextSlam;
        float damageSinceStagger;
        bool staggered;
        bool telegraphing;
        Renderer[] renderers;
        Vector3 baseScale;

        void Awake()
        {
            currentHp = maxHp;
            renderers = GetComponentsInChildren<Renderer>();
            baseScale = transform.localScale;
        }

        void OnEnable()
        {
            if (HeatSystem.Instance != null)
                HeatSystem.Instance.TitanForcedChanged += Activate;
        }

        void OnDisable()
        {
            if (HeatSystem.Instance != null)
                HeatSystem.Instance.TitanForcedChanged -= Activate;
        }

        public void Activate()
        {
            active = true;
            gameObject.SetActive(true);
            Debug.Log("[MEGATRONUS] Grua-Fera awakened.");
        }

        void Update()
        {
            if (!active || staggered || telegraphing)
                return;

            if (player == null)
            {
                var k = FindAnyObjectByType<KryptonController>();
                if (k == null)
                    return;
                player = k.transform;
            }

            Vector3 flat = player.position - transform.position;
            flat.y = 0f;
            float dist = flat.magnitude;

            if (flat.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(flat.normalized), 3f * Time.deltaTime);

            if (dist > slamRange)
            {
                transform.position += flat.normalized * moveSpeed * Time.deltaTime;
            }
            else if (Time.time >= nextSlam)
            {
                nextSlam = Time.time + slamCooldown;
                StartCoroutine(SlamRoutine());
            }
        }

        IEnumerator SlamRoutine()
        {
            telegraphing = true;

            // Telegraph: swell + red glow so the player can Perfect Dodge.
            float t = 0f;
            var block = new MaterialPropertyBlock();
            while (t < telegraphSeconds)
            {
                t += Time.deltaTime;
                float k = 1f + 0.15f * Mathf.Sin(t / telegraphSeconds * Mathf.PI);
                transform.localScale = baseScale * k;
                block.SetColor("_EmissionColor", Color.Lerp(Color.black, new Color(3f, 0.3f, 0.1f), t / telegraphSeconds));
                foreach (var r in renderers)
                    if (r != null)
                        r.SetPropertyBlock(block);
                yield return null;
            }

            transform.localScale = baseScale;
            foreach (var r in renderers)
                if (r != null)
                    r.SetPropertyBlock(null);

            // Impact.
            CombatFeel.SparkBurst(transform.position, new Color(1f, 0.3f, 0.1f), 50);
            if (CombatFeel.Instance != null)
                CombatFeel.Instance.Shake(0.5f);

            if (player != null)
            {
                float dist = Vector3.Distance(player.position, transform.position);
                if (dist <= slamRadius)
                {
                    var combat = player.GetComponent<KryptonCombat>();
                    var hp = player.GetComponent<PlayerHealth>();
                    if (hp != null && (combat == null || !combat.IsInvulnerable))
                        hp.TakeDamage(slamDamage, false);
                }
            }

            telegraphing = false;
        }

        public void TakeDamage(float amount, bool heavy)
        {
            if (!active)
                return;

            float final = staggered ? amount * 2f : amount;
            currentHp -= final;
            damageSinceStagger += final;

            if (!staggered && damageSinceStagger >= staggerThreshold && currentHp > 0f)
            {
                damageSinceStagger = 0f;
                StartCoroutine(StaggerRoutine());
            }

            if (currentHp <= 0f)
            {
                CombatFeel.SparkBurst(transform.position + Vector3.up * 2f, new Color(1f, 0.8f, 0.3f), 80);
                EssenceWallet.Instance?.AddUnbanked(40);
                NightFeedClout.Instance?.AddClout(20);
                Died?.Invoke();
                Destroy(gameObject);
            }
        }

        IEnumerator StaggerRoutine()
        {
            staggered = true;
            var block = new MaterialPropertyBlock();
            block.SetColor("_EmissionColor", new Color(1f, 1f, 0.2f) * 2f);
            foreach (var r in renderers)
                if (r != null)
                    r.SetPropertyBlock(block);

            MissionManager.Instance?.ShowBanner("STAGGERED!", "Strike now - it takes double damage!", 2f, new Color(1f, 0.95f, 0.3f));

            yield return new WaitForSeconds(staggerSeconds);

            foreach (var r in renderers)
                if (r != null)
                    r.SetPropertyBlock(null);
            staggered = false;
        }
    }
}
