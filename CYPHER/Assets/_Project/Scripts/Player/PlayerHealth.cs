using System.Collections;
using UnityEngine;
using Cypher.Combat;
using Cypher.Systems;

namespace Cypher.Player
{
    /// <summary>
    /// Krypton's HP. Monster hits come through <see cref="TakeHit"/> so KryptonCombat can dodge, block or
    /// parry them first and play the matching reaction. Falling during the night hunt is a checkpoint
    /// (back on his feet at the plaza); anywhere else he is carried back to the Residential College.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHp = 160f;
        [SerializeField] float currentHp = 160f;
        [SerializeField] float regenDelay = 6f;
        [SerializeField] float regenPerSecond = 4f;

        public float CurrentHp => currentHp;
        public float MaxHp => maxHp;
        public bool IsDead { get; private set; }
        public event System.Action Downed;

        float lastDamage = -99f;
        GUIStyle vignetteStyle;

        void Start()
        {
            float mult = ResonanceState.Instance != null ? ResonanceState.Instance.NightHpMultiplier : 1f;
            maxHp = 160f * mult;
            currentHp = maxHp;
        }

        void Update()
        {
            if (!IsDead && Time.time - lastDamage > regenDelay && currentHp < maxHp)
                currentHp = Mathf.Min(maxHp, currentHp + regenPerSecond * Time.deltaTime);
        }

        public void TakeHit(HitInfo hit)
        {
            if (IsDead)
                return;
            var combat = GetComponent<KryptonCombat>();
            var defense = combat != null ? combat.Defend(ref hit) : KryptonCombat.Defense.None;
            if (defense == KryptonCombat.Defense.Negated)
                return;

            Apply(hit.damage, hit.kind != HitKind.Light);
            if (IsDead)
                return;
            if (defense == KryptonCombat.Defense.None)
            {
                CombatFeel.Instance?.Shake(hit.kind == HitKind.Light ? 0.15f : 0.32f);
                CombatAudio.Impact(hit.point, hit.kind);
                combat?.OnHurt(hit);
            }
        }

        public void TakeDamage(float amount, bool heavy)
        {
            if (IsDead)
                return;
            var combat = GetComponent<KryptonCombat>();
            if (combat != null && combat.IsInvulnerable)
                return;
            Apply(amount, heavy);
            if (!IsDead && amount > 0f)
                GetComponent<KryptonAnimatorDriver>()?.PlayHit();
        }

        public void ApplyRawDamage(float amount) => TakeDamage(amount, true);

        void Apply(float amount, bool heavy)
        {
            float filtered = EstadoDeAco.Instance != null ? EstadoDeAco.Instance.FilterDamage(amount, heavy) : amount;
            currentHp = Mathf.Max(0f, currentHp - filtered);
            lastDamage = Time.time;
            if (currentHp <= 0f)
                Die();
        }

        void Die()
        {
            IsDead = true;
            Downed?.Invoke();
            Debug.Log("[MEGATRONUS] Krypton downed.");

            var ragdoll = GetComponent<KryptonRagdoll>();
            bool limp = ragdoll != null && ragdoll.Activate(-transform.forward);
            if (!limp)
                GetComponent<KryptonAnimatorDriver>()?.PlayDeath();

            var mm = MissionManager.Instance;
            bool hunt = mm != null && (mm.Step == Ch1Step.HuntWaves || mm.Step == Ch1Step.HuntBoss || mm.Step == Ch1Step.CluePickup);
            if (hunt)
                StartCoroutine(RiseAgain(ragdoll));
            else
            {
                EssenceWallet.Instance?.LoseUnbankedOnDown();
                StartCoroutine(ReturnToHubAfter(2.8f));
            }
        }

        IEnumerator RiseAgain(KryptonRagdoll ragdoll)
        {
            MissionManager.Instance?.ShowBanner("DOWN", "Zhang Xian: \"Get up. Daniel never stayed down.\"", 3f, new Color(1f, 0.3f, 0.4f));
            yield return new WaitForSecondsRealtime(3.2f);

            var plaza = FindAnyObjectByType<Cypher.Core.NeonPlazaMarker>();
            Vector3 pos = plaza != null ? plaza.transform.position + new Vector3(0f, 0f, -9f) : transform.position;
            pos = SnapToGround(pos);

            ragdoll?.Deactivate();
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = pos + Vector3.up * 0.1f;
            if (cc != null) cc.enabled = true;

            currentHp = maxHp;
            IsDead = false;
            GetComponent<KryptonAnimatorDriver>()?.ReturnToLocomotion(0.05f);
        }

        static Vector3 SnapToGround(Vector3 p)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 60f, Vector3.down, 140f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 result = p;
            foreach (var h in hits)
            {
                if (h.collider.GetComponentInParent<KryptonController>() != null) continue;
                if (h.distance < best) { best = h.distance; result = h.point; }
            }
            return result;
        }

        IEnumerator ReturnToHubAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            var hub = FindAnyObjectByType<Cypher.Core.ResidentialCollegeHub>();
            if (hub != null)
                hub.ReturnToHub();
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene("RC_Hub");
        }

        void OnGUI()
        {
            if (IsDead || currentHp >= maxHp * 0.35f) return;
            vignetteStyle ??= new GUIStyle();
            float a = Mathf.Lerp(0.35f, 0f, currentHp / (maxHp * 0.35f)) * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f));
            var prev = GUI.color;
            GUI.color = new Color(0.8f, 0f, 0.1f, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, 18), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - 18, Screen.width, 18), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 0, 18, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Screen.width - 18, 0, 18, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
