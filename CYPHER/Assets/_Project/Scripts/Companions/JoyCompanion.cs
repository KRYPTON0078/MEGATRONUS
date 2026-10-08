using UnityEngine;
using Cypher.Player;

namespace Cypher.Companions
{
    /// <summary>
    /// Joy call-in + fragile HP. Critical HP triggers Krypton's Ruptura.
    /// Ch1: verse assist + one Nome Apagado execute.
    /// </summary>
    public class JoyCompanion : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHp = 80f;
        [SerializeField] float criticalThreshold = 0.25f;
        [SerializeField] float currentHp = 80f;
        [SerializeField] bool nomeApagadoAvailable = true;

        public float CurrentHp => currentHp;
        public bool IsCritical => currentHp / maxHp <= criticalThreshold;

        public void TakeDamage(float amount, bool heavy)
        {
            currentHp = Mathf.Max(0f, currentHp - amount);
            if (IsCritical || currentHp <= 0f)
                RupturaController.Instance?.NotifyJoyCritical();
        }

        public void NotifyGrabbed()
        {
            RupturaController.Instance?.NotifyJoyCritical();
        }

        /// <summary>Tab / skill: execute a staggered elite once per night in Ch1.</summary>
        public bool TryNomeApagado(IDamageable staggeredElite)
        {
            if (!nomeApagadoAvailable || staggeredElite == null)
                return false;

            staggeredElite.TakeDamage(9999f, true);
            nomeApagadoAvailable = false;
            Debug.Log("[MEGATRONUS] Zhang Xian - Nome Apagado (execute)");
            return true;
        }

        public void ResetNightCharges()
        {
            nomeApagadoAvailable = true;
            currentHp = maxHp;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                // Find nearest enemy with IDamageable in front â€” stub: log only.
                Debug.Log("[MEGATRONUS] Zhang Xian call-in (wire target for Nome Apagado)");
            }
        }
    }
}
