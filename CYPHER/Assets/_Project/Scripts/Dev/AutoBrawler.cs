#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Reflection;
using Cypher.Combat;
using Cypher.Player;
using UnityEngine;

namespace Cypher.Dev
{
    /// <summary>
    /// Playtest bot for automated verification: walks Krypton to the nearest enemy and fights
    /// through the same input buffer the keyboard uses (punch/kick strings, heavies, finishers,
    /// dodges on telegraphs). Added at runtime by the MCP test scripts only.
    /// Stripped from shipping player builds.
    /// </summary>
    public class AutoBrawler : MonoBehaviour
    {
        public bool godMode;
        public float dodgeChance = 0.6f;

        KryptonCombat combat;
        KryptonController ctrl;
        PlayerHealth health;
        MethodInfo buffer, dodge;
        System.Type actType;
        FieldInfo hpField;
        float nextAct;
        int step;
        MonsterBrain lastDodged;

        static readonly string[] Pattern = { "Punch", "Punch", "Kick", "Kick", "Punch", "Kick", "Kick", "Heavy" };

        void Start()
        {
            combat = GetComponent<KryptonCombat>();
            ctrl = GetComponent<KryptonController>();
            health = GetComponent<PlayerHealth>();
            const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
            buffer = typeof(KryptonCombat).GetMethod("Buffer", f);
            dodge = typeof(KryptonCombat).GetMethod("TryDodge", f);
            actType = typeof(KryptonCombat).GetNestedType("Act", BindingFlags.NonPublic);
            hpField = typeof(PlayerHealth).GetField("currentHp", f);
        }

        void Update()
        {
            if (combat == null || ctrl == null || buffer == null) return;
            if (godMode && health != null && hpField != null) hpField.SetValue(health, health.MaxHp);

            var target = CombatTargets.Pick(transform.position, transform.forward, 60f, 180f);
            if (target == null) return;
            Vector3 to = CombatTargets.Flat(target.transform.position - transform.position);
            float dist = to.magnitude - target.Radius;

            foreach (var t in CombatTargets.All)
            {
                if (t is MonsterBrain mb && mb.IsWindingUp && mb != lastDodged
                    && CombatTargets.Flat(mb.transform.position - transform.position).magnitude < 4.5f)
                {
                    lastDodged = mb;
                    if (Random.value < dodgeChance) dodge?.Invoke(combat, null);
                    return;
                }
            }

            if (dist > 2.2f && !combat.IsActing)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 720f * Time.deltaTime);
                ctrl.SetForcedVelocity(to.normalized * Mathf.Min(ctrl.RunSpeed, dist * 2f));
                return;
            }

            if (Time.time < nextAct) return;
            string act = target.HpFraction <= 0.3f && (target.IsStaggered || target.IsDowned) ? "Finisher" : Pattern[step++ % Pattern.Length];
            buffer.Invoke(combat, new[] { System.Enum.Parse(actType, act) });
            nextAct = Time.time + Random.Range(0.28f, 0.5f);
        }
    }
}
#endif
