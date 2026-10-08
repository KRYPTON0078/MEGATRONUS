using UnityEngine;
using Cypher.Core;
using Cypher.Player;
using Cypher.Systems;

namespace Cypher.Systems
{
    /// <summary>
    /// Chapter 1 final boss â€” BERMA, the Possessed Drill.
    /// Scripted arena stub: phases + boss chip through AÃ§o.
    /// </summary>
    public class BermaBoss : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHp = 2000f;
        [SerializeField] float currentHp = 2000f;
        [SerializeField] int phase = 1;
        [SerializeField] float bossChip = 15f;

        public int Phase => phase;

        void Start()
        {
            Debug.Log("[MEGATRONUS] BERMA arena start â€” Iron Seal fracture");
        }

        public void TakeDamage(float amount, bool heavy)
        {
            currentHp -= amount;

            if (phase == 1 && currentHp < maxHp * 0.6f)
            {
                phase = 2;
                Debug.Log("[MEGATRONUS] BERMA phase 2");
            }

            if (phase == 2 && currentHp < maxHp * 0.3f)
            {
                phase = 3;
                Debug.Log("[MEGATRONUS] BERMA phase 3 â€” seal pulse (chips AÃ§o)");
                EstadoDeAco.Instance?.ApplyBossChipDamage(bossChip);
            }

            if (currentHp <= 0f)
                Defeat();
        }

        void Defeat()
        {
            NightFeedClout.Instance?.AddClout(100);
            EssenceWallet.Instance?.AddUnbanked(100);
            Debug.Log("[MEGATRONUS] BERMA defeated â€” Iron still cracked. Library is glowing (Ch2 hook).");

            if (GameState.Instance != null)
                GameState.Instance.SetPeriod(PlayPeriod.DawnCutscene);
        }
    }
}
