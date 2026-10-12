using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Locked-behind third-person follow camera. Mouse does NOT orbit and does NOT aim the character;
    /// WASD turns facing. Speed widens the FOV and pulls the camera back with a little extra lag, impacts
    /// punch the FOV, and a lock-on target is kept in frame between Krypton and the foe.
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
        [SerializeField] float sprintFov = 72f;
        [SerializeField] float fovSmooth = 5f;
        [SerializeField] float speedPullBack = 1.1f;
        [SerializeField] float collisionRadius = 0.3f;

        readonly RaycastHit[] camHits = new RaycastHit[16];

        Vector3 lookAheadOffset;
        Camera cam;
        KryptonController krypton;
        KryptonCombat combat;
        Vector3 lockLook;
        float lockWeight;
        float smoothFov;

        /// <summary>World-space shake offset written by CombatFeel each frame.</summary>
        public static Vector3 ShakeOffset;
        static float fovPunch;

        /// <summary>Momentary FOV kick (negative = zoom in) that springs back.</summary>
        public static void Punch(float degrees) => fovPunch += degrees;

        public void SetTarget(Transform t)
        {
            target = t;
            krypton = t != null ? t.GetComponent<KryptonController>() : null;
            combat = t != null ? t.GetComponent<KryptonCombat>() : null;
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam != null && cam.fieldOfView > 1f)
                baseFov = cam.fieldOfView;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void LateUpdate()
        {
            if (target == null)
                return;

            if (krypton == null)
                krypton = target.GetComponent<KryptonController>();
            if (combat == null)
                combat = target.GetComponent<KryptonCombat>();

            float speed01 = krypton != null ? Mathf.Clamp01(krypton.CurrentPlanarSpeed / krypton.SprintSpeed) : 0f;

            Vector3 ahead = target.forward * lookAhead;
            if (krypton != null && krypton.CurrentPlanarSpeed > 0.5f)
                ahead = new Vector3(target.forward.x, 0f, target.forward.z).normalized * lookAhead;
            lookAheadOffset = Vector3.Lerp(lookAheadOffset, ahead, lookAheadSmooth * Time.deltaTime);

            Vector3 off = offset;
            off.z -= speedPullBack * speed01 * speed01;
            off.y += 0.25f * speed01;

            // Lock-on: swing the camera behind Krypton along the line to the target.
            var lockT = combat != null ? combat.LockTarget : null;
            bool locked = lockT != null && lockT.IsAlive;
            lockWeight = Mathf.MoveTowards(lockWeight, locked ? 1f : 0f, Time.deltaTime * 3f);
            Quaternion basis = target.rotation;
            if (locked)
            {
                Vector3 to = lockT.transform.position - target.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.25f)
                    basis = Quaternion.Slerp(target.rotation, Quaternion.LookRotation(to.normalized), lockWeight);
                lockLook = Vector3.Lerp(target.position, lockT.transform.position, 0.4f);
            }

            Vector3 desired = target.position + basis * off + lookAheadOffset * 0.25f;
            float follow = Mathf.Lerp(followSpeed, followSpeed * 0.65f, speed01);
            transform.position = Vector3.Lerp(transform.position, desired, follow * Time.deltaTime) + ShakeOffset;
            transform.position = Collide(target.position + Vector3.up * lookHeight, transform.position);

            Vector3 look = target.position + Vector3.up * lookHeight + lookAheadOffset * 0.2f;
            if (lockWeight > 0.001f)
                look = Vector3.Lerp(look, lockLook + Vector3.up * lookHeight, lockWeight * 0.6f);
            transform.LookAt(look);

            if (cam != null)
            {
                if (smoothFov < 1f) smoothFov = baseFov;
                float targetFov = Mathf.Lerp(baseFov, sprintFov, speed01 * speed01);
                smoothFov = Mathf.Lerp(smoothFov, targetFov, fovSmooth * Time.unscaledDeltaTime);
                cam.fieldOfView = smoothFov + fovPunch;
                fovPunch = Mathf.Lerp(fovPunch, 0f, 8f * Time.unscaledDeltaTime);
            }
        }

        /// <summary>Pulls the camera in front of walls between Krypton and the lens; characters never block.</summary>
        Vector3 Collide(Vector3 pivot, Vector3 pos)
        {
            Vector3 dir = pos - pivot;
            float len = dir.magnitude;
            if (len < 0.01f)
                return pos;
            dir /= len;

            int n = Physics.SphereCastNonAlloc(pivot, collisionRadius, dir, camHits, len, ~0, QueryTriggerInteraction.Ignore);
            float best = len;
            for (int i = 0; i < n; i++)
            {
                var h = camHits[i];
                var c = h.collider;
                if (h.distance <= 0f || c is CharacterController || c.attachedRigidbody != null || c.transform.IsChildOf(target)
                    || c.GetComponentInParent<Animator>() != null)
                    continue;
                if (h.distance < best)
                    best = h.distance;
            }
            return best < len ? pivot + dir * Mathf.Max(0.35f, best - 0.05f) : pos;
        }
    }
}
