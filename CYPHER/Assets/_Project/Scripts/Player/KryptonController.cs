using UnityEngine;
using Cypher.Combat;

namespace Cypher.Player
{
    /// <summary>
    /// Camera-relative WASD; the character faces the move direction. Run is the default pace,
    /// Shift sprints, Ctrl walks, Left Alt jumps. Hard stops and 180-degree reversals at speed raise
    /// <see cref="HardStop"/> / <see cref="Pivot"/> so the animator can play plant-and-turn clips.
    /// KryptonCombat takes over movement while an action plays (lunges, dodges, hit stuns).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class KryptonController : MonoBehaviour
    {
        [Header("Speeds")]
        [SerializeField] float walkSpeed = 2.6f;
        [SerializeField] float runSpeed = 5.8f;
        [SerializeField] float sprintSpeed = 8.4f;

        [Header("Feel")]
        [SerializeField] float acceleration = 26f;
        [SerializeField] float deceleration = 20f;
        [SerializeField] float stopDuration = 0.42f;
        [SerializeField] float rotationSpeed = 13f;
        [SerializeField] float airControl = 0.35f;

        [Header("Plant and turn")]
        [SerializeField] float hardStopMinSpeed = 6f;
        [SerializeField] float pivotMinSpeed = 5.5f;
        [SerializeField] float pivotAngle = 140f;
        [SerializeField] float pivotDuration = 0.5f;

        [Header("Jump")]
        [SerializeField] float jumpHeight = 1.35f;
        [SerializeField] float gravity = -28f;
        [SerializeField] float groundedStick = -2.5f;

        [SerializeField] Transform cameraPivot;

        CharacterController controller;
        Vector3 horizontalVelocity;
        float verticalVelocity;
        bool wasGrounded = true;
        bool hadInput;
        float stopDecel;
        float pivotUntil = -1f;
        Vector3 pivotDir;
        float stepDistance;
        bool forcedThisFrame;
        Vector3 forcedVelocity;

        public float CurrentPlanarSpeed => new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude;
        public float NormalizedSpeed => Mathf.Clamp01(CurrentPlanarSpeed / sprintSpeed);
        public float SprintSpeed => sprintSpeed;
        public float RunSpeed => runSpeed;
        public bool IsSprinting { get; private set; }
        public bool IsGrounded => controller != null && controller.isGrounded;
        public bool IsJumping { get; private set; }
        public bool IsPivoting => Time.time < pivotUntil;
        /// <summary>Camera-relative input direction (zero when no keys are held).</summary>
        public Vector3 WishDirection { get; private set; }
        /// <summary>Set by combat while an action owns the body: no steering, no facing from input.</summary>
        public bool InputLocked { get; set; }
        /// <summary>Speed cap multiplier (blocking walks slowly).</summary>
        public float SpeedScale { get; set; } = 1f;

        public event System.Action HardStop;
        public event System.Action Pivot;

        /// <summary>Combat drives the body this frame (lunge, dodge, knockback).</summary>
        public void SetForcedVelocity(Vector3 v)
        {
            v.y = 0f;
            forcedVelocity = v;
            forcedThisFrame = true;
        }

        public void ClearMomentum() => horizontalVelocity = Vector3.zero;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot == null && Camera.main != null)
                cameraPivot = Camera.main.transform;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            if (cameraPivot == null && Camera.main != null)
                cameraPivot = Camera.main.transform;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 input = new Vector3(h, 0f, v);
            if (input.sqrMagnitude > 1f) input.Normalize();

            Vector3 wishDir = Vector3.zero;
            if (input.sqrMagnitude > 0.001f)
            {
                if (cameraPivot != null)
                {
                    Vector3 forward = CombatTargets.Flat(cameraPivot.forward).normalized;
                    Vector3 right = CombatTargets.Flat(cameraPivot.right).normalized;
                    wishDir = forward * input.z + right * input.x;
                    if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
                }
                else wishDir = input.normalized;
            }
            WishDirection = wishDir;
            bool hasInput = wishDir.sqrMagnitude > 0.001f;

            if (forcedThisFrame)
            {
                horizontalVelocity = forcedVelocity;
                forcedThisFrame = false;
                IsSprinting = false;
            }
            else if (InputLocked)
            {
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, deceleration * 1.5f * Time.deltaTime);
                IsSprinting = false;
            }
            else
            {
                Steer(wishDir, hasInput);
            }
            hadInput = hasInput;

            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f)
                    verticalVelocity = groundedStick;

                if (!InputLocked && Input.GetKeyDown(KeyCode.LeftAlt))
                {
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    IsJumping = true;
                }

                if (!wasGrounded)
                {
                    IsJumping = false;
                    CombatAudio.Footstep(transform.position, 1f);
                }
            }

            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            wasGrounded = controller.isGrounded;

            Footsteps();
        }

        void Steer(Vector3 wishDir, bool hasInput)
        {
            bool wantsSprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float targetSpeed = 0f;
            if (hasInput)
            {
                if (wantsSprint) targetSpeed = sprintSpeed;
                else if (Input.GetKey(KeyCode.LeftControl)) targetSpeed = walkSpeed;
                else targetSpeed = runSpeed;
            }
            targetSpeed *= SpeedScale;
            IsSprinting = wantsSprint && hasInput && SpeedScale >= 0.99f;

            float speed = CurrentPlanarSpeed;
            bool grounded = controller.isGrounded;

            // 180 at speed: plant, turn through the pivot clip, push off the other way.
            if (grounded && hasInput && !IsPivoting && speed > pivotMinSpeed
                && Vector3.Angle(horizontalVelocity, wishDir) > pivotAngle)
            {
                pivotUntil = Time.time + pivotDuration;
                pivotDir = wishDir;
                Pivot?.Invoke();
            }

            if (IsPivoting)
            {
                float u = 1f - (pivotUntil - Time.time) / pivotDuration;
                if (hasInput) pivotDir = wishDir;
                Vector3 target = u < 0.45f ? Vector3.zero : pivotDir * targetSpeed * Mathf.InverseLerp(0.45f, 1f, u);
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, target, acceleration * 1.4f * Time.deltaTime);
                Quaternion face = Quaternion.LookRotation(pivotDir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, face, 200f / pivotDuration * Time.deltaTime);
                return;
            }

            // Releasing the keys at speed plants the feet for a short skid rather than an instant halt.
            if (grounded && !hasInput && hadInput && speed > hardStopMinSpeed)
            {
                stopDecel = speed / stopDuration;
                HardStop?.Invoke();
            }

            Vector3 desired = wishDir * targetSpeed;
            float accel;
            if (!hasInput) accel = speed > 0.01f ? Mathf.Max(stopDecel, deceleration) : deceleration;
            else
            {
                stopDecel = 0f;
                accel = desired.sqrMagnitude > horizontalVelocity.sqrMagnitude ? acceleration : deceleration;
                // Sharp re-steer at speed carries momentum through an arc instead of snapping.
                float turn = Vector3.Angle(horizontalVelocity, desired);
                if (speed > 4f && turn > 60f) accel *= 0.75f;
            }
            if (!grounded) accel *= airControl;

            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, accel * Time.deltaTime);

            Vector3 face2 = CombatTargets.Flat(hasInput ? Vector3.Lerp(horizontalVelocity.normalized, wishDir, 0.5f) : horizontalVelocity);
            if (face2.sqrMagnitude > 0.05f)
            {
                Quaternion targetRot = Quaternion.LookRotation(face2.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
        }

        void Footsteps()
        {
            float speed = CurrentPlanarSpeed;
            if (!controller.isGrounded || speed < 0.6f)
            {
                stepDistance = 0f;
                return;
            }
            stepDistance += speed * Time.deltaTime;
            float stride = Mathf.Lerp(0.7f, 2.3f, speed / sprintSpeed);
            if (stepDistance >= stride)
            {
                stepDistance -= stride;
                CombatAudio.Footstep(transform.position, speed / sprintSpeed);
            }
        }
    }
}
