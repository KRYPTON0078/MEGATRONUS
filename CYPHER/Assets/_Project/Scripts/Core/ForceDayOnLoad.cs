using UnityEngine;

namespace Cypher.Core
{
    /// <summary>Ensures GameState is Day when Campus_Day loads (e.g. straight from the intro).</summary>
    public class ForceDayOnLoad : MonoBehaviour
    {
        void Start()
        {
            if (GameState.Instance == null)
                new GameObject("GameState").AddComponent<GameState>();
            GameState.Instance.SetPeriod(PlayPeriod.Day);
        }
    }
}
