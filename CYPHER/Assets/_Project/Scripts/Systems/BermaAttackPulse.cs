using UnityEngine;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// BERMA periodically pulses damage at the player (boss chip through Aço).
    /// </summary>
    public class BermaAttackPulse : MonoBehaviour
    {
        [SerializeField] float interval = 2.5f;
        [SerializeField] float damage = 18f;
        [SerializeField] float range = 22f;

        float _next;

        void Update()
        {
            if (Time.time < _next)
                return;

            _next = Time.time + interval;
            var player = FindAnyObjectByType<KryptonController>();
            if (player == null)
                return;

            if (Vector3.Distance(transform.position, player.transform.position) > range)
                return;

            var aco = EstadoDeAco.Instance;
            if (aco != null)
                aco.ApplyBossChipDamage(damage);
            else
                player.GetComponent<PlayerHealth>()?.TakeDamage(damage, true);
        }
    }
}
