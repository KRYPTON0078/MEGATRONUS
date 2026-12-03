using UnityEngine;
using Cypher.Player;

namespace Cypher.Systems
{
    /// <summary>
    /// While the player is in the E2 lobby / doorway, the solid OSM MeshCollider is disabled
    /// so they can walk through the real doors into the interior shell.
    /// </summary>
    public class LibraryDoorPassage : MonoBehaviour
    {
        [SerializeField] Collider[] shellColliders;
        [SerializeField] Transform doorLeft;
        [SerializeField] Transform doorRight;
        [SerializeField] float openAngle = 95f;
        [SerializeField] float openSpeed = 220f;

        int inside;
        float open01;

        public void Bind(Collider[] shells, Transform left, Transform right)
        {
            shellColliders = shells;
            doorLeft = left;
            doorRight = right;
        }

        void Update()
        {
            float target = inside > 0 ? 1f : 0f;
            open01 = Mathf.MoveTowards(open01, target, (openSpeed / Mathf.Max(1f, openAngle)) * Time.deltaTime);
            if (doorLeft != null)
                doorLeft.localRotation = Quaternion.Euler(0f, -openAngle * open01, 0f);
            if (doorRight != null)
                doorRight.localRotation = Quaternion.Euler(0f, openAngle * open01, 0f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<KryptonController>() == null) return;
            inside++;
            SetShellEnabled(false);
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<KryptonController>() == null) return;
            inside = Mathf.Max(0, inside - 1);
            if (inside == 0) SetShellEnabled(true);
        }

        void SetShellEnabled(bool on)
        {
            if (shellColliders == null) return;
            foreach (var c in shellColliders)
                if (c != null) c.enabled = on;
        }
    }
}
