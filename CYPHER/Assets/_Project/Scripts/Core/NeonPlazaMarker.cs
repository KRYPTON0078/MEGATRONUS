using UnityEngine;

namespace Cypher.Core
{
    /// <summary>
    /// Greybox FST neon plaza marker — place emissive quads / wet plane here for the "whoa" shot.
    /// </summary>
    public class NeonPlazaMarker : MonoBehaviour
    {
        [SerializeField] Color essenciaCyan = new Color(0f, 1f, 1f);

        void OnDrawGizmos()
        {
            Gizmos.color = essenciaCyan;
            Gizmos.DrawWireCube(transform.position, new Vector3(20f, 0.1f, 20f));
        }
    }
}
