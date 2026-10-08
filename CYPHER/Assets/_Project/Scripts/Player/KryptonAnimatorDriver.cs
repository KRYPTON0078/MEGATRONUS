using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Drives the Mixamo / Humanoid Animator from cyberpunk locomotion + combat inputs.
    /// Parameters: Speed (0-1), Jump (bool), Attack / AttackHeavy / Dodge / Die triggers.
    /// Safe no-op when no Animator is present (primitive fallback).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class KryptonAnimatorDriver : MonoBehaviour
    {
        [SerializeField] float damp = 10f;

        CharacterController controller;
        KryptonController krypton;
        Animator anim;
        float smoothedSpeed;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int JumpHash = Animator.StringToHash("Jump");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int AttackHeavyHash = Animator.StringToHash("AttackHeavy");
        static readonly int DodgeHash = Animator.StringToHash("Dodge");

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            krypton = GetComponent<KryptonController>();
            anim = GetComponentInChildren<Animator>();
        }

        void Update()
        {
            if (anim == null)
                anim = GetComponentInChildren<Animator>();
            if (anim == null || anim.runtimeAnimatorController == null)
                return;

            float target = krypton != null ? krypton.NormalizedSpeed : 0f;
            if (krypton == null)
            {
                var v = controller.velocity;
                v.y = 0f;
                target = Mathf.Clamp01(v.magnitude / 8.4f);
            }

            smoothedSpeed = Mathf.Lerp(smoothedSpeed, target, damp * Time.deltaTime);
            anim.SetFloat(SpeedHash, smoothedSpeed);

            // When only Walk exists, speed the clip up for sprint so it still reads as running.
            float playRate = 1f;
            if (krypton != null && krypton.IsSprinting) playRate = 1.55f;
            else if (smoothedSpeed > 0.55f) playRate = 1.2f;
            anim.speed = playRate;

            if (HasParam(JumpHash))
                anim.SetBool(JumpHash, krypton != null && krypton.IsJumping);

            if (Input.GetMouseButtonDown(0))
                anim.SetTrigger(AttackHash);
            if (Input.GetMouseButtonDown(1))
                anim.SetTrigger(AttackHeavyHash);
            if (Input.GetKeyDown(KeyCode.Space))
                anim.SetTrigger(DodgeHash);
        }

        bool HasParam(int hash)
        {
            foreach (var p in anim.parameters)
                if (p.nameHash == hash) return true;
            return false;
        }
    }
}
