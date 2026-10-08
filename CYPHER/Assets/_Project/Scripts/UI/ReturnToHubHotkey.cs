using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.Core;

namespace Cypher.UI
{
    /// <summary>Press H to return to the Residential College hub.</summary>
    public class ReturnToHubHotkey : MonoBehaviour
    {
        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.H))
                return;

            var hub = FindAnyObjectByType<ResidentialCollegeHub>();
            if (hub != null)
                hub.ReturnToHub();
            else
                SceneManager.LoadScene("RC_Hub");
        }
    }
}
