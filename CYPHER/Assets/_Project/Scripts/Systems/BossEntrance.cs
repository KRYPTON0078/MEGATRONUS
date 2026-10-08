using UnityEngine;
using UnityEngine.SceneManagement;

namespace Cypher.Systems
{
    /// <summary>
    /// Walk into this trigger to enter the BERMA lab arena.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BossEntrance : MonoBehaviour
    {
        [SerializeField] string bossSceneName = "FST_Lab_Boss";

        void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<Cypher.Player.KryptonController>() == null)
                return;

            SceneManager.LoadScene(bossSceneName);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.4f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(Vector3.zero, Vector3.one);
        }
    }
}
