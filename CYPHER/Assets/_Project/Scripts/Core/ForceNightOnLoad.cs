using UnityEngine;
using Cypher.Core;

namespace Cypher.Core
{
    /// <summary>Ensures GameState is Night when Campus_Night loads.</summary>
    public class ForceNightOnLoad : MonoBehaviour
    {
        void Start()
        {
            if (GameState.Instance != null)
                GameState.Instance.SetPeriod(PlayPeriod.Night);
        }
    }
}
