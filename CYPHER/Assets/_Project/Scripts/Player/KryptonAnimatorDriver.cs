using UnityEngine;
using Cypher.Combat;

namespace Cypher.Player
{
    /// <summary>
    /// Drives the Humanoid Animator from locomotion + combat.
    /// Action controller (Mixamo build, has "ActRate"): Speed (m/s, stride-matched blend), Combat (0..1 idle
    /// to fight stance), LocoRate, Jump; every move / dodge / reaction is a named full-body state that
    /// KryptonCombat cross-fades into through <see cref="Play"/>.
    /// Legacy controller: Attack / AttackHeavy / Dodge / Hit / Die triggers from mouse and Space.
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
        float combatBlend;
        int comboIndex;
        float lastLightTime = -999f;
        ClipTimingTable timings;
        float stopPlayedAt = -9f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int LocoRateHash = Animator.StringToHash("LocoRate");
        static readonly int JumpHash = Animator.StringToHash("Jump");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int ComboHash = Animator.StringToHash("Combo");
        static readonly int AttackHeavyHash = Animator.StringToHash("AttackHeavy");
        static readonly int DodgeHash = Animator.StringToHash("Dodge");
        static readonly int HitHash = Animator.StringToHash("Hit");
        static readonly int DieHash = Animator.StringToHash("Die");
        static readonly int ActRateHash = Animator.StringToHash("ActRate");
        static readonly int CombatHash = Animator.StringToHash("Combat");
        static readonly int LocomotionHash = Animator.StringToHash("Locomotion");

        /// <summary>True when the Animator has the named-action layout (Mixamo build).</summary>
        public bool ActionMode => Ready() && HasParam(ActRateHash);
        /// <summary>Fight stance target, set by KryptonCombat when enemies are near.</summary>
        public bool InCombat { get; set; }
        public ClipTimingTable Timings => timings;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            krypton = GetComponent<KryptonController>();
            profile = GetComponent<KryptonLocomotionProfile>();
            anim = GetComponentInChildren<Animator>();
            timings = Resources.Load<ClipTimingTable>("Combat/KryptonTimings");
        }

        void OnEnable()
        {
            if (krypton == null) krypton = GetComponent<KryptonController>();
            if (krypton != null)
            {
                krypton.HardStop += OnHardStop;
                krypton.Pivot += OnPivot;
            }
        }

        void OnDisable()
        {
            if (krypton != null)
            {
                krypton.HardStop -= OnHardStop;
                krypton.Pivot -= OnPivot;
            }
        }

        bool Ready()
        {
            if (anim == null)
                anim = GetComponentInChildren<Animator>();
            return anim != null && anim.runtimeAnimatorController != null && anim.isActiveAndEnabled;
        }

        public bool HasState(string state) => Ready() && anim.HasState(0, Animator.StringToHash(state));

        /// <summary>Clip length in seconds at play rate 1 (0 when unknown).</summary>
        public float Length(string state) => timings != null && timings.TryGet(state, out var e) ? e.length : 0f;

        /// <summary>Cross-fades the base layer into a named action state.</summary>
        /// <param name="startAt">Clip seconds to skip (lead-in before the move proper).</param>
        public bool Play(string state, float fade = 0.08f, float rate = 1f, float startAt = 0f)
        {
            if (!ActionMode) return false;
            int hash = Animator.StringToHash(state);
            if (!anim.HasState(0, hash)) return false;
            anim.SetFloat(ActRateHash, rate);
            anim.CrossFadeInFixedTime(hash, fade, 0, startAt);
            return true;
        }

        public void SetRate(float rate)
        {
            if (ActionMode) anim.SetFloat(ActRateHash, rate);
        }

        public void ReturnToLocomotion(float fade = 0.15f)
        {
            if (!ActionMode) return;
            anim.SetFloat(ActRateHash, 1f);
            anim.CrossFadeInFixedTime(LocomotionHash, fade, 0);
        }

        /// <summary>Normalized time of <paramref name="state"/> when it is current (or being faded into), else -1.</summary>
        public float StateTime(string state)
        {
            if (!Ready()) return -1f;
            int hash = Animator.StringToHash(state);
            if (anim.IsInTransition(0))
            {
                var next = anim.GetNextAnimatorStateInfo(0);
                if (next.shortNameHash == hash) return next.normalizedTime;
            }
            var cur = anim.GetCurrentAnimatorStateInfo(0);
            return cur.shortNameHash == hash ? cur.normalizedTime : -1f;
        }

        public bool InLocomotion
        {
            get
            {
                if (!Ready()) return true;
                var cur = anim.GetCurrentAnimatorStateInfo(0);
                return cur.shortNameHash == LocomotionHash && !anim.IsInTransition(0);
            }
        }

        public void PlayHit()
        {
            if (!Ready()) return;
            if (ActionMode) Play("hit_head_light", 0.06f, 1.2f);
            else if (HasParam(HitHash)) anim.SetTrigger(HitHash);
        }

        public void PlayDeath()
        {
            if (!Ready()) return;
            if (ActionMode) Play("death", 0.1f);
            else if (HasParam(DieHash)) anim.SetTrigger(DieHash);
        }

        void OnHardStop()
        {
            if (!ActionMode || krypton == null || krypton.InputLocked || !InLocomotion) return;
            if (Play("run_stop", 0.12f, 1.15f)) stopPlayedAt = Time.time;
        }

        void OnPivot()
        {
            if (!ActionMode || krypton == null || krypton.InputLocked) return;
            float len = Length("run_turn180");
            Play("run_turn180", 0.1f, len > 0.1f ? Mathf.Clamp(len / 0.62f, 0.9f, 2.2f) : 1.4f);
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
                // beyond the fastest clip the cycle plays faster instead of the feet sliding.
                anim.SetFloat(SpeedHash, smoothedSpeed);
                float top = Mathf.Max(profile.runClipSpeed, profile.sprintClipSpeed);
                float rate = smoothedSpeed > top ? Mathf.Min(smoothedSpeed / top, profile.maxOverspeedRate) : 1f;
                if (HasParam(LocoRateHash)) anim.SetFloat(LocoRateHash, rate);
                anim.speed = 1f;
            }
            else
            {
                anim.SetFloat(SpeedHash, Mathf.Clamp01(smoothedSpeed / 8.4f));
                anim.speed = krypton != null && krypton.IsSprinting ? 1.55f : smoothedSpeed > 4.6f ? 1.2f : 1f;
            }

            if (HasParam(JumpHash))
                anim.SetBool(JumpHash, krypton != null && krypton.IsJumping);

            if (ActionMode)
            {
                combatBlend = Mathf.MoveTowards(combatBlend, InCombat ? 1f : 0f, Time.deltaTime * 2.5f);
                if (HasParam(CombatHash)) anim.SetFloat(CombatHash, combatBlend);

                // Pressing on out of a skid hands straight back to the run.
                if (krypton != null && Time.time - stopPlayedAt > 0.12f && StateTime("run_stop") >= 0f
                    && krypton.WishDirection.sqrMagnitude > 0.01f)
                {
                    ReturnToLocomotion(0.18f);
                    stopPlayedAt = -9f;
                }
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                comboIndex = Time.time - lastLightTime > comboWindow ? 0 : (comboIndex + 1) % 3;
                lastLightTime = Time.time;
                if (HasParam(ComboHash)) anim.SetInteger(ComboHash, comboIndex);
                if (HasParam(AttackHash)) anim.SetTrigger(AttackHash);
            }
            if (Input.GetMouseButtonDown(1) && HasParam(AttackHeavyHash))
                anim.SetTrigger(AttackHeavyHash);
            if (Input.GetKeyDown(KeyCode.Space) && HasParam(DodgeHash))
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
