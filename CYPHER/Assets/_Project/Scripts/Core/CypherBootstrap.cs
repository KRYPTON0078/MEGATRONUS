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

            GraphicsQuality.LoadAndApply();
            if (FindAnyObjectByType<LightBudgetTicker>() == null)
            {
                var ticker = new GameObject("LightBudget");
                ticker.AddComponent<LightBudgetTicker>();
                if (dontDestroy)
                    DontDestroyOnLoad(ticker);
            }

            if (FindAnyObjectByType<CypherHud>() == null)
            {
                var hud = new GameObject("CypherHud");
                hud.AddComponent<CypherHud>();
                hud.AddComponent<ObjectiveHud>();
                hud.AddComponent<CampusWarpUI>();
                hud.AddComponent<CampusMapUI>();
                hud.AddComponent<GunWheelUI>();
                if (dontDestroy)
                    DontDestroyOnLoad(hud);
            }
            else
            {
                var hud = FindAnyObjectByType<CypherHud>();
                if (hud != null)
                {
                    if (hud.GetComponent<CampusWarpUI>() == null) hud.gameObject.AddComponent<CampusWarpUI>();
                    if (hud.GetComponent<CampusMapUI>() == null) hud.gameObject.AddComponent<CampusMapUI>();
                    if (hud.GetComponent<GunWheelUI>() == null) hud.gameObject.AddComponent<GunWheelUI>();
                }
            }

            if (FindAnyObjectByType<LibraryMissionAnchors>() == null)
                gameObject.AddComponent<LibraryMissionAnchors>();

            // The singletons above persist on their own objects. This object carries scene-specific
            // systems (hub menu, night director...) and must die with its scene.

            Debug.Log("[MEGATRONUS] Bootstrap ready — open RC_Hub and use ResidentialCollegeHub buttons.");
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
