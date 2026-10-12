using System.Collections.Generic;
using UnityEngine;

namespace Cypher.Combat
{
    public enum HitKind { Light, Heavy, Knockdown, Finisher }

    public struct HitInfo
    {
        public float damage;
        public HitKind kind;
        public Vector3 point;
        /// <summary>Horizontal push direction, attacker to victim.</summary>
        public Vector3 direction;
        public GameObject attacker;
        public bool unblockable;
    }

    /// <summary>Anything Krypton can lock on to and strike with the full reaction set.</summary>
    public interface IHitReceiver
    {
        Transform transform { get; }
        bool IsAlive { get; }
        bool IsDowned { get; }
        bool IsStaggered { get; }
        float HpFraction { get; }
        float Radius { get; }
        void ReceiveHit(HitInfo hit);
        /// <summary>Krypton parried this attacker's swing.</summary>
        void OnParried();
    }

    /// <summary>Live enemies for lock-on, motion warp and hit resolution (no physics queries needed).</summary>
    public static class CombatTargets
    {
        static readonly List<IHitReceiver> all = new List<IHitReceiver>();
        public static IReadOnlyList<IHitReceiver> All => all;

        public static void Register(IHitReceiver r) { if (!all.Contains(r)) all.Add(r); }
        public static void Unregister(IHitReceiver r) => all.Remove(r);

        public static int CountAlive(Vector3 around, float radius)
        {
            int n = 0;
            foreach (var t in all)
                if (t != null && t.IsAlive && Flat(t.transform.position - around).magnitude <= radius) n++;
            return n;
        }

        /// <summary>Best target for a swing: close, and near the direction the player is pushing or facing.</summary>
        public static IHitReceiver Pick(Vector3 from, Vector3 aimDir, float maxDistance, float maxAngle = 75f)
        {
            IHitReceiver best = null;
            float bestScore = float.MaxValue;
            aimDir = Flat(aimDir).normalized;
            foreach (var t in all)
            {
                if (t == null || !t.IsAlive) continue;
                Vector3 to = Flat(t.transform.position - from);
                float d = to.magnitude;
                if (d > maxDistance) continue;
                float ang = d > 0.01f && aimDir.sqrMagnitude > 0.01f ? Vector3.Angle(aimDir, to) : 0f;
                if (ang > maxAngle && d > 1.6f) continue;
                float score = d + ang * 0.045f;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            return best;
        }

        public static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
