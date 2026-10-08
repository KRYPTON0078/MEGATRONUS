using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// First-version feel: camera-relative WASD, character faces move direction
    /// (keys turn you). Mouse is for combat clicks only — not aim-facing, not orbit.
    /// Jump = Left Alt, Dodge = Space. Drives Animator via KryptonAnimatorDriver.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class KryptonController : MonoBehaviour
    {
        [Header("Speeds")]
        [SerializeField] float walkSpeed = 2.2f;
        [SerializeField] float runSpeed = 5.5f;
        [SerializeField] float sprintSpeed = 8.4f;

        [Header("Feel")]
        [SerializeField] float acceleration = 18f;
        [SerializeField] float deceleration = 22f;
        [SerializeField] float stopPlantDecel = 30f;
        [SerializeField] float rotationSpeed = 14f;
        [SerializeField] float airControl = 0.35f;

        [Header("Jump")]
        [SerializeField] float jumpHeight = 1.35f;
        [SerializeField] float gravity = -28f;
        [SerializeField] float groundedStick = -2.5f;

        [SerializeField] Transform cameraPivot;

        CharacterController controller;
        Vector3 horizontalVelocity;
        float verticalVelocity;
        bool wasGrounded = true;

        public float CurrentPlanarSpeed => new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude;
        public float NormalizedSpeed => Mathf.Clamp01(CurrentPlanarSpeed / sprintSpeed);
        public bool IsSprinting { get; private set; }
        public bool IsGrounded => controller != null && controller.isGrounded;
        public bool IsJumping { get; private set; }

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
            if (cameraPivot != null && input.sqrMagnitude > 0.001f)
            {
                Vector3 forward = cameraPivot.forward;
                Vector3 right = cameraPivot.right;
                forward.y = 0f;
                right.y = 0f;
                forward.Normalize();
                right.Normalize();
                wishDir = forward * input.z + right * input.x;
                if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
            }
            else if (input.sqrMagnitude > 0.001f)
            {
                wishDir = input.normalized;
            }

            bool wantsSprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float targetSpeed = 0f;
            if (wishDir.sqrMagnitude > 0.001f)
            {
                if (wantsSprint) targetSpeed = sprintSpeed;
                else if (Input.GetKey(KeyCode.LeftControl)) targetSpeed = walkSpeed;
                else targetSpeed = runSpeed;
            }
            IsSprinting = wantsSprint && targetSpeed >= sprintSpeed - 0.1f;

            Vector3 desired = wishDir * targetSpeed;
            bool stopping = desired.sqrMagnitude < 0.01f && horizontalVelocity.sqrMagnitude > 0.01f;
            float accel = stopping
                ? stopPlantDecel
                : (desired.sqrMagnitude > horizontalVelocity.sqrMagnitude ? acceleration : deceleration);
            if (!controller.isGrounded) accel *= airControl;

            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, accel * Time.deltaTime);

            // Face the direction of the keys you're pressing (first-version feel).
            Vector3 face = horizontalVelocity;
            face.y = 0f;
            if (face.sqrMagnitude > 0.05f)
            {
                Quaternion targetRot = Quaternion.LookRotation(face.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f)
                    verticalVelocity = groundedStick;

                if (Input.GetKeyDown(KeyCode.LeftAlt))
                {
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    IsJumping = true;
                }

                if (!wasGrounded)
                    IsJumping = false;
            }

            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            wasGrounded = controller.isGrounded;
        }
    }
}
