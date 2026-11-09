using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>Reapplies the night point-light budget a few times a second as the player moves.</summary>
    public class LightBudgetTicker : MonoBehaviour
    {
        float next;

        void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.35f;
            GraphicsQuality.ApplyPointLightBudget();
        }
    }
}
