using UnityEngine;
using Cypher.Systems;

namespace Cypher.Player
{
    /// <summary>
    /// Wukong-feel melee: 3-hit light combo chain, heavy strike, Perfect Dodge
    /// (i-frames + slow-mo + afterimages). Feeds CombatFeel for hit-stop,
    /// camera shake, spark bursts and the staff trail.
    /// </summary>
    public class KryptonCombat : MonoBehaviour
    {
        [Header("Melee")]
        [SerializeField] float[] comboDamage = { 10f, 12f, 18f };
        [SerializeField] float comboWindow = 0.9f;
        [SerializeField] float heavyDamage = 25f;
        [SerializeField] float attackRange = 2.2f;
        [SerializeField] LayerMask enemyMask = ~0;

        [Header("Perfect Dodge")]
        [SerializeField] float dodgeDuration = 0.35f;
        [SerializeField] float dodgeIFrames = 0.25f;
        [SerializeField] float slowMoScale = 0.25f;
        [SerializeField] float slowMoDuration = 0.2f;
        [SerializeField] float dodgeCooldown = 0.6f;

        float lastDodgeTime = -999f;
        float lastLightTime = -999f;
        int comboIndex; // 0..2 -> displayed as hit 1..3
        bool iFrames;
        CombatFeel feel;

        public bool IsInvulnerable => iFrames || (EstadoDeAco.Instance != null && EstadoDeAco.Instance.IsActive);

        void Awake()
        {
            feel = GetComponent<CombatFeel>();
            if (feel == null)
                feel = gameObject.AddComponent<CombatFeel>();
        }

        void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                // Combo chain: continue within the window, otherwise restart.
                if (Time.time - lastLightTime > comboWindow)
                    comboIndex = 0;
                else
                    comboIndex = (comboIndex + 1) % comboDamage.Length;
                lastLightTime = Time.time;

                TryAttack(comboDamage[comboIndex], heavy: false, comboIndex + 1);
            }

            if (Input.GetMouseButtonDown(1))
            {
                comboIndex = 0;
                TryAttack(heavyDamage, heavy: true, 0);
            }

            if (Input.GetKeyDown(KeyCode.Space))
                TryPerfectDodge();
        }

        void TryAttack(float damage, bool heavy, int comboNumber)
        {
            feel?.OnSwing();

            Vector3 center = transform.position + transform.forward * 1.2f + Vector3.up * 1f;
            var hits = Physics.OverlapSphere(center, attackRange * 0.5f, enemyMask);
            bool connected = false;
            Vector3 hitPoint = center;

            foreach (var hit in hits)
            {
                var damageable = hit.GetComponent<IDamageable>() ?? hit.GetComponentInParent<IDamageable>();
                if (damageable == null || (Object)damageable == this)
                    continue;
                if (hit.GetComponentInParent<KryptonController>() != null)
                    continue;

                float finalDamage = damage;
                if (RupturaController.Instance != null && RupturaController.Instance.IsActive)
                    finalDamage *= 2f;

                damageable.TakeDamage(finalDamage, heavy || comboNumber >= 3);
                connected = true;
                hitPoint = hit.ClosestPoint(center);
            }

            if (connected)
                feel?.OnHitConnect(hitPoint, heavy, comboNumber);
        }

        void TryPerfectDodge()
        {
            if (Time.time - lastDodgeTime < dodgeCooldown)
                return;

            lastDodgeTime = Time.time;
            feel?.OnDodge();
            StartCoroutine(DodgeRoutine());
        }

        System.Collections.IEnumerator DodgeRoutine()
        {
            iFrames = true;
            Time.timeScale = slowMoScale;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;

            yield return new WaitForSecondsRealtime(slowMoDuration);
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;

            yield return new WaitForSeconds(Mathf.Max(0f, dodgeIFrames - dodgeDuration));
            iFrames = false;
        }
    }

    public interface IDamageable
    {
        void TakeDamage(float amount, bool heavy);
    }
}
