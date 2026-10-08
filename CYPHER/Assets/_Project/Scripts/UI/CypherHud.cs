using UnityEngine;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// Minimal HUD for Essencia, Heat, NightFeed clout.
    /// </summary>
    public class CypherHud : MonoBehaviour
    {
        [SerializeField] bool drawOnGui = true;

        void OnGUI()
        {
            if (!drawOnGui)
                return;

            int unbanked = EssenceWallet.Instance != null ? EssenceWallet.Instance.Unbanked : 0;
            int banked = EssenceWallet.Instance != null ? EssenceWallet.Instance.Banked : 0;
            int heat = HeatSystem.Instance != null ? HeatSystem.Instance.Heat : 0;
            int clout = NightFeedClout.Instance != null ? NightFeedClout.Instance.Clout : 0;

            GUILayout.BeginArea(new Rect(12, 12, 320, 120));
            GUILayout.Label($"MEGATRONUS  |  Essencia {unbanked} (banked {banked})");
            GUILayout.Label($"Heat {heat}/5  |  NightFeed clout {clout}");
            if (HeatSystem.Instance != null && HeatSystem.Instance.TitanForced)
                GUILayout.Label("! TITAN FORCED - EXTRACT");
            GUILayout.EndArea();
        }
    }
}
