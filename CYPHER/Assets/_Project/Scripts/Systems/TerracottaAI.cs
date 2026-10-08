using UnityEngine;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// Terracotta patrol / chase. Spots player → Heat + chase + melee.
    /// </summary>
    [RequireComponent(typeof(TerracottaGuard))]
    public class TerracottaAI : MonoBehaviour
    {
        [SerializeField] float sightRange = 14f;
        [SerializeField] float attackRange = 1.8f;
        [SerializeField] float moveSpeed = 3.5f;
        [SerializeField] float attackDamage = 12f;
        [SerializeField] float attackCooldown = 1.2f;

        Transform _player;
        float _nextAttack;
        bool _aggro;
        TerracottaGuard _guard;

        void Awake()
        {
            _guard = GetComponent<TerracottaGuard>();
        }

        void Update()
        {
            if (_player == null)
            {
                var k = FindAnyObjectByType<KryptonController>();
                if (k != null)
                    _player = k.transform;
                else
                    return;
            }

            float dist = Vector3.Distance(transform.position, _player.position);
            if (!_aggro && dist <= sightRange)
            {
                _aggro = true;
                _guard.OnPlayerSpotted();
            }

            if (!_aggro)
                return;

            Vector3 flat = _player.position - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(flat.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 8f * Time.deltaTime);
            }

            if (dist > attackRange)
            {
                transform.position += transform.forward * moveSpeed * Time.deltaTime;
            }
            else if (Time.time >= _nextAttack)
            {
                _nextAttack = Time.time + attackCooldown;
                var hp = _player.GetComponent<PlayerHealth>();
                hp?.TakeDamage(attackDamage, false);
            }
        }
    }
}
