using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.Core;
using Cypher.InputSys;

namespace Cypher.UI
{
    /// <summary>Press H / Start to return to the Residential College hub.</summary>
    public class ReturnToHubHotkey : MonoBehaviour
    {
        void Update()
        {
            if (!GameInput.HubDown)
                return;

            var hub = FindAnyObjectByType<ResidentialCollegeHub>();
            if (hub != null)
                hub.ReturnToHub();
            else
                SceneManager.LoadScene("RC_Hub");
        }
    }
}
