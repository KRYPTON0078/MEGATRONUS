using UnityEngine;
using Cypher.Core;
using Cypher.Systems;
using Cypher.UI;

namespace Cypher.Core
{
    /// <summary>
    /// Drop on an empty GameObject in Boot / RC_Hub to auto-wire singleton systems.
    /// </summary>
    public class CypherBootstrap : MonoBehaviour
    {
        [SerializeField] bool dontDestroy = true;

        void Awake()
        {
            Ensure<GameState>();
            Ensure<ResonanceState>();
            Ensure<EssenceWallet>();
            Ensure<HeatSystem>();
            Ensure<NightFeedClout>();
            Ensure<MissionManager>();

            if (FindAnyObjectByType<CypherHud>() == null)
            {
                var hud = new GameObject("CypherHud");
                hud.AddComponent<CypherHud>();
                hud.AddComponent<ObjectiveHud>();
                if (dontDestroy)
                    DontDestroyOnLoad(hud);
            }

            if (dontDestroy)
                DontDestroyOnLoad(gameObject);

            Debug.Log("[MEGATRONUS] Bootstrap ready â€” open RC_Hub and use ResidentialCollegeHub buttons.");
        }

        void Ensure<T>() where T : Component
        {
            if (FindAnyObjectByType<T>() != null)
                return;

            var go = new GameObject(typeof(T).Name);
            go.AddComponent<T>();
            if (dontDestroy)
                DontDestroyOnLoad(go);
        }
    }
}
