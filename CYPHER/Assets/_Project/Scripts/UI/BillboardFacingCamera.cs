using UnityEngine;

namespace Cypher.UI
{
    /// <summary>Keeps world TextMesh labels readable while orbiting the campus.</summary>
    public class BillboardFacingCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
