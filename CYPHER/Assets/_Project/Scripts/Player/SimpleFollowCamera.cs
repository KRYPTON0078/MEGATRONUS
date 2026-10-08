using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Locked-behind third-person follow camera. Mouse does NOT orbit and does
    /// NOT aim the character — WASD turns facing. Sprint FOV kick + look-ahead.
    /// </summary>
    public class SimpleFollowCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Vector3 offset = new Vector3(0f, 2.2f, -4.5f);
        [SerializeField] float followSpeed = 10f;
        [SerializeField] float lookHeight = 1.45f;
        [SerializeField] float lookAhead = 1.6f;
        [SerializeField] float lookAheadSmooth = 6f;
        [SerializeField] float baseFov = 60f;
        [SerializeField] float sprintFov = 68f;
        [SerializeField] float fovSmooth = 5f;

        Vector3 lookAheadOffset;
        Camera cam;
        KryptonController krypton;

        /// <summary>World-space shake offset written by CombatFeel each frame.</summary>
        public static Vector3 ShakeOffset;

        public void SetTarget(Transform t)
        {
            target = t;
            krypton = t != null ? t.GetComponent<KryptonController>() : null;
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam != null && cam.fieldOfView > 1f)
                baseFov = cam.fieldOfView;

            // Visible cursor for Hub UI and combat clicks (facing is WASD-only).
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void LateUpdate()
        {
            if (target == null)
                return;

            if (krypton == null)
                krypton = target.GetComponent<KryptonController>();

            Vector3 ahead = target.forward * lookAhead;
            if (krypton != null && krypton.CurrentPlanarSpeed > 0.5f)
                ahead = new Vector3(target.forward.x, 0f, target.forward.z).normalized * lookAhead;
            lookAheadOffset = Vector3.Lerp(lookAheadOffset, ahead, lookAheadSmooth * Time.deltaTime);

            Vector3 desired = target.position + target.rotation * offset + lookAheadOffset * 0.25f;
            transform.position = Vector3.Lerp(transform.position, desired, followSpeed * Time.deltaTime) + ShakeOffset;
            transform.LookAt(target.position + Vector3.up * lookHeight + lookAheadOffset * 0.2f);

            if (cam != null)
            {
                float targetFov = (krypton != null && krypton.IsSprinting) ? sprintFov : baseFov;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, fovSmooth * Time.deltaTime);
            }
        }
    }
}
