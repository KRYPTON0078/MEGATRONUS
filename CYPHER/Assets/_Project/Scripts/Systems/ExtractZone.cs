using UnityEngine;
using Cypher.Core;

namespace Cypher.Systems
{
    /// <summary>
    /// Walk into this trigger at night to extract back to the RC hub.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ExtractZone : MonoBehaviour
    {
        void Reset()
        {
            var col = GetComponent<Collider>();
            col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player") && other.GetComponentInParent<Cypher.Player.KryptonController>() == null)
                return;

            var hub = FindAnyObjectByType<ResidentialCollegeHub>();
            if (hub != null)
            {
                EssenceWallet.Instance?.BankAll();
                HeatSystem.Instance?.ResetHeat();
                hub.ReturnToHub();
            }
            else
            {
                EssenceWallet.Instance?.BankAll();
                UnityEngine.SceneManagement.SceneManager.LoadScene("RC_Hub");
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0f, 1f, 0.6f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(Vector3.zero, Vector3.one);
        }
    }
}
