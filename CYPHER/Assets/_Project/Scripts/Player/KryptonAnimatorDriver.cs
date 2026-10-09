using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Drives the Humanoid Animator from cyberpunk locomotion + combat inputs.
    /// Parameters: Speed (m/s, matched to the clips' measured stride speeds), LocoRate (locomotion
    /// play rate past the run clip), Jump (bool), Attack / AttackHeavy / Dodge / Hit / Die triggers.
    /// Safe no-op when no Animator is present (primitive fallback).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class KryptonAnimatorDriver : MonoBehaviour
    {
        [SerializeField] float damp = 10f;
        [SerializeField] float comboWindow = 0.9f;

        CharacterController controller;
        KryptonController krypton;
        KryptonLocomotionProfile profile;
        Animator anim;
        float smoothedSpeed;
        int comboIndex;
        float lastLightTime = -999f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int LocoRateHash = Animator.StringToHash("LocoRate");
        static readonly int JumpHash = Animator.StringToHash("Jump");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int ComboHash = Animator.StringToHash("Combo");
        static readonly int AttackHeavyHash = Animator.StringToHash("AttackHeavy");
        static readonly int DodgeHash = Animator.StringToHash("Dodge");
        static readonly int HitHash = Animator.StringToHash("Hit");
        static readonly int DieHash = Animator.StringToHash("Die");

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            krypton = GetComponent<KryptonController>();
            profile = GetComponent<KryptonLocomotionProfile>();
            anim = GetComponentInChildren<Animator>();
        }

        bool Ready()
        {
            if (anim == null)
                anim = GetComponentInChildren<Animator>();
            return anim != null && anim.runtimeAnimatorController != null && anim.isActiveAndEnabled;
        }

        public void PlayHit()
        {
            if (Ready() && HasParam(HitHash)) anim.SetTrigger(HitHash);
        }

        public void PlayDeath()
        {
            if (Ready() && HasParam(DieHash)) anim.SetTrigger(DieHash);
        }

        void Update()
        {
            if (!Ready())
                return;

            float speed;
            if (krypton != null)
                speed = krypton.CurrentPlanarSpeed;
            else
            {
                var v = controller.velocity;
                v.y = 0f;
                speed = v.magnitude;
            }
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-damp * Time.deltaTime));

            if (profile != null)
            {
                // Within the clips' range the blend tree itself matches stride to ground speed;
                // beyond the run clip (sprint) the cycle plays faster instead of the feet sliding.
                anim.SetFloat(SpeedHash, smoothedSpeed);
                float top = Mathf.Max(profile.runClipSpeed, profile.sprintClipSpeed);
                float rate = smoothedSpeed > top ? Mathf.Min(smoothedSpeed / top, profile.maxOverspeedRate) : 1f;
                if (HasParam(LocoRateHash)) anim.SetFloat(LocoRateHash, rate);
                anim.speed = 1f;
            }
            else
            {
                // Legacy controller: Speed is normalised 0-1 and the whole Animator is sped up.
                anim.SetFloat(SpeedHash, Mathf.Clamp01(smoothedSpeed / 8.4f));
                anim.speed = krypton != null && krypton.IsSprinting ? 1.55f : smoothedSpeed > 4.6f ? 1.2f : 1f;
            }

            if (HasParam(JumpHash))
                anim.SetBool(JumpHash, krypton != null && krypton.IsJumping);

            if (Input.GetMouseButtonDown(0))
            {
                // Same chain rule as KryptonCombat: continue within the window, otherwise restart.
                comboIndex = Time.time - lastLightTime > comboWindow ? 0 : (comboIndex + 1) % 3;
                lastLightTime = Time.time;
                if (HasParam(ComboHash)) anim.SetInteger(ComboHash, comboIndex);
                anim.SetTrigger(AttackHash);
            }
            if (Input.GetMouseButtonDown(1))
                anim.SetTrigger(AttackHeavyHash);
            if (Input.GetKeyDown(KeyCode.Space))
                anim.SetTrigger(DodgeHash);
        }

        RuntimeAnimatorController paramsOf;
        readonly System.Collections.Generic.HashSet<int> paramHashes = new System.Collections.Generic.HashSet<int>();

        bool HasParam(int hash)
        {
            if (paramsOf != anim.runtimeAnimatorController)
            {
                paramsOf = anim.runtimeAnimatorController;
                paramHashes.Clear();
                foreach (var p in anim.parameters)
                    paramHashes.Add(p.nameHash);
            }
            return paramHashes.Contains(hash);
        }
    }
}
