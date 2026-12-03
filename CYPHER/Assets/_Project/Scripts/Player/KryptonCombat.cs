using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cypher.Combat;
using Cypher.Systems;
using Cypher.InputSys;

namespace Cypher.Player
{
    /// <summary>
    /// Data-driven street fighting. Punch chain (LMB / J) and kick chain (RMB / K) share one combo
    /// counter, so mixed strings flow (jab, cross, high kick, spinning back kick). Context moves: flying
    /// side kick out of a sprint, knee / elbow on a staggered foe, low kick on a downed one. L is the
    /// hurricane kick then a leg sweep, F the finisher. Space dodges toward the held direction with
    /// i-frames (perfect dodge = slow motion + crit), Q blocks (tap just before impact = parry).
    /// Tab / middle mouse locks on. Every strike motion-warps to its target and lands on the frame the
    /// clip's limb is at full extension (measured by the builder into ClipTimingTable).
    /// </summary>
    public class KryptonCombat : MonoBehaviour
    {
        [System.Serializable]
        public class Move
        {
            public string id;
            public float damage;
            public HitKind kind;
            public float rate = 1f;
            public float lunge = 2.4f;
            public bool aoe;
            public float radius;
            public float hitFallback = 0.32f;
            public float lengthFallback = 0.85f;
        }

        static Move M(string id, float dmg, HitKind kind, float rate, float lunge = 2.4f, bool aoe = false, float radius = 0f) =>
            new Move { id = id, damage = dmg, kind = kind, rate = rate, lunge = lunge, aoe = aoe, radius = radius };

        readonly Move[] punchChain =
        {
            M("jab", 8f, HitKind.Light, 1.3f),
            M("cross", 10f, HitKind.Light, 1.25f),
            M("lead_hook", 12f, HitKind.Light, 1.2f),
            M("uppercut", 18f, HitKind.Heavy, 1.15f),
        };
        readonly Move[] kickChain =
        {
            M("kick_front", 12f, HitKind.Light, 1.2f, 2.6f),
            M("kick_roundhouse", 16f, HitKind.Heavy, 1.15f, 2.6f),
            M("kick_high", 18f, HitKind.Heavy, 1.1f, 2.6f),
            M("kick_spinback", 26f, HitKind.Knockdown, 1.05f, 2.8f),
        };
        readonly Move knee = M("knee", 20f, HitKind.Heavy, 1.2f, 1.6f);
        readonly Move elbow = M("elbow", 15f, HitKind.Heavy, 1.25f, 1.6f);
        readonly Move lowKick = M("kick_low", 12f, HitKind.Heavy, 1.2f, 2.2f);
        readonly Move flyingKick = M("kick_flying", 28f, HitKind.Knockdown, 1.1f, 7.5f);
        readonly Move hurricane = M("kick_hurricane", 30f, HitKind.Knockdown, 1.05f, 2f, true, 2.9f);
        readonly Move legSweep = M("leg_sweep", 14f, HitKind.Knockdown, 1.15f, 1.5f, true, 2.6f);
        readonly Move finisher = M("finisher_knee", 999f, HitKind.Finisher, 1f, 4.5f);

        [Header("Flow")]
        [SerializeField] float comboWindow = 0.75f;
        [SerializeField] float bufferWindow = 0.45f;
        [SerializeField] float lockRange = 18f;

        [Header("Dodge")]
        [SerializeField] float dodgeCooldown = 0.25f;
        [SerializeField] float iFrameStart = 0.03f;
        [SerializeField] float iFrameEnd = 0.36f;

        [Header("Block")]
        [SerializeField] float parryWindow = 0.2f;
        [SerializeField] float blockDamageScale = 0.2f;

        [Header("Legacy (no action animator)")]
        [SerializeField] LayerMask enemyMask = ~0;

        enum Act { None, Punch, Kick, Heavy, Finisher }

        KryptonController ctrl;
        KryptonAnimatorDriver driver;
        CombatFeel feel;
        Coroutine routine;
        Act buffered;
        float bufferedAt = -9f;
        int comboStep;
        int heavyStep;
        float lastActionEnd = -9f;
        float lastDodge = -9f;
        bool acting, dodging, blocking, stunned, cancelOpen;
        float actionStarted;
        bool iFrames;
        float blockStart;
        float critUntil;
        float lastCombatTime = -9f;
        int comboHits;
        float lastHitTime = -9f;
        float perfectFlashUntil;
        string flashText;
        readonly List<IHitReceiver> scratch = new List<IHitReceiver>();

        public bool IsInvulnerable => iFrames || (EstadoDeAco.Instance != null && EstadoDeAco.Instance.IsActive);
        public bool IsActing => acting || dodging || stunned;
        public bool IsBlocking => blocking;
        public IHitReceiver LockTarget { get; private set; }
        public int ComboHits => Time.time - lastHitTime < 2.2f ? comboHits : 0;

        void Awake()
        {
            ctrl = GetComponent<KryptonController>();
            driver = GetComponent<KryptonAnimatorDriver>();
            feel = GetComponent<CombatFeel>();
            if (feel == null)
                feel = gameObject.AddComponent<CombatFeel>();
        }

        void OnDisable()
        {
            if (ctrl != null)
            {
                ctrl.InputLocked = false;
                ctrl.SpeedScale = 1f;
            }
            acting = dodging = blocking = stunned = iFrames = false;
        }

        bool ActionAnimator => driver != null && driver.ActionMode;

        void Update()
        {
            if (Time.timeScale < 0.01f) return;
            ReadInput();
            UpdateLock();

            bool enemiesNear = CombatTargets.CountAlive(transform.position, 14f) > 0;
            if (enemiesNear) lastCombatTime = Time.time;
            if (driver != null) driver.InCombat = Time.time - lastCombatTime < 4f;

            // Standing still while locked: square up to the target.
            if (LockTarget != null && !IsActing && !blocking && ctrl != null && ctrl.CurrentPlanarSpeed < 0.5f)
                FaceTowards(LockTarget.transform.position, 540f);
            if (blocking)
                FaceTowards(LockTarget != null ? LockTarget.transform.position : transform.position + transform.forward, 360f);

            TryConsumeBuffer();
        }

        void ReadInput()
        {
            // Guns steal LMB / X; keep kicks and specials.
            var guns = GetComponent<Cypher.Weapons.GunLoadout>();
            bool gunOut = guns != null && guns.HasGunOut;
            if (!gunOut && GameInput.PunchDown) Buffer(Act.Punch);
            if (GameInput.KickDown) Buffer(Act.Kick);
            if (GameInput.HeavyDown) Buffer(Act.Heavy);
            if (GameInput.FinisherDown) Buffer(Act.Finisher);

            if (GameInput.LockOnDown)
                ToggleLock();

            if (GameInput.DodgeDown)
                TryDodge();

            bool blockHeld = GameInput.BlockHeld;
            if (blockHeld && !blocking && !acting && !dodging && !stunned) StartBlock();
            else if (!blockHeld && blocking) EndBlock();
        }

        void Buffer(Act a)
        {
            buffered = a;
            bufferedAt = Time.time;
        }

        void TryConsumeBuffer()
        {
            if (buffered == Act.None) return;
            if (Time.time - bufferedAt > bufferWindow) { buffered = Act.None; return; }
            if (dodging || stunned || blocking) return;
            if (acting && !cancelOpen) return;

            var a = buffered;
            buffered = Act.None;
            if (Time.time - lastActionEnd > comboWindow && !acting) comboStep = 0;
            var target = PickTarget(a == Act.Finisher ? 4.5f : 7.5f);
            var move = Choose(a, target);
            if (move == null) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(RunMove(move, target));
        }

        Move Choose(Act a, IHitReceiver target)
        {
            float dist = target != null ? CombatTargets.Flat(target.transform.position - transform.position).magnitude - target.Radius : 99f;
            bool sprinting = ctrl != null && ctrl.CurrentPlanarSpeed > ctrl.RunSpeed + 0.8f;
            switch (a)
            {
                case Act.Finisher:
                    if (target == null || !(target.HpFraction <= 0.3f || target.IsStaggered || target.IsDowned))
                    {
                        Flash("NO OPENING");
                        return null;
                    }
                    return finisher;
                case Act.Heavy:
                {
                    var m = heavyStep % 2 == 0 ? hurricane : legSweep;
                    heavyStep++;
                    comboStep = 0;
                    return m;
                }
                case Act.Kick:
                {
                    if (sprinting && dist > 2.5f) { comboStep = 0; return flyingKick; }
                    if (target != null && target.IsDowned && dist < 2.2f) return lowKick;
                    int s = comboStep;
                    comboStep = (comboStep + 1) % kickChain.Length;
                    if (target != null && target.IsStaggered && dist < 1.3f && s >= 1) return knee;
                    return kickChain[s];
                }
                default:
                {
                    if (sprinting && dist > 3f) { comboStep = 0; return flyingKick; }
                    int s = comboStep;
                    comboStep = (comboStep + 1) % punchChain.Length;
                    if (target != null && target.IsStaggered && dist < 1.2f && s == 2) return elbow;
                    return punchChain[s];
                }
            }
        }

        IHitReceiver PickTarget(float range)
        {
            if (LockTarget != null && LockTarget.IsAlive)
                return LockTarget;
            Vector3 aim = ctrl != null && ctrl.WishDirection.sqrMagnitude > 0.01f ? ctrl.WishDirection : transform.forward;
            return CombatTargets.Pick(transform.position, aim, range);
        }

        // ------------------------------------------------------------------ strikes

        void Timing(Move m, out float length, out float hit, out float reach)
        {
            length = m.lengthFallback;
            hit = m.hitFallback;
            reach = 0.9f;
            var table = driver != null ? driver.Timings : null;
            if (table != null && table.TryGet(m.id, out var e))
            {
                length = e.length;
                hit = Mathf.Clamp(e.hit, 0.08f, e.length * 0.9f);
                reach = Mathf.Max(0.5f, e.reach);
            }
        }

        IEnumerator RunMove(Move m, IHitReceiver target)
        {
            acting = true;
            cancelOpen = false;
            actionStarted = Time.time;
            if (ctrl != null) ctrl.InputLocked = true;
            lastCombatTime = Time.time;

            Timing(m, out float length, out float hitAt, out float reach);
            float rate = m.rate;
            bool cinematic = m.kind == HitKind.Finisher;
            if (cinematic) feel?.SlowMo(0.45f, 0.55f);

            // Mocap strikes open with a slow lead-in; trim it and cap the wind-up so inputs feel immediate.
            float maxWind = m.kind switch
            {
                HitKind.Light => 0.36f,
                HitKind.Heavy => 0.5f,
                HitKind.Knockdown => 0.62f,
                _ => 0.9f,
            };
            float skip = cinematic ? 0f : Mathf.Min(hitAt * 0.35f, Mathf.Max(0f, hitAt - maxWind * rate));
            if ((hitAt - skip) / rate > maxWind) rate = Mathf.Min(2.1f, (hitAt - skip) / maxWind);

            bool animated = ActionAnimator && driver.Play(m.id, 0.07f, rate, skip);
            if (!animated) LegacyTrigger(m);
            feel?.OnSwing();

            float hitT = (hitAt - skip) / rate;
            float endT = (length - skip) / rate;
            float range = Mathf.Clamp(reach + 0.55f, 1.25f, 2.6f);
            bool whooshed = false;

            float t = 0f;
            while (t < hitT)
            {
                t += Time.deltaTime;
                if (!whooshed && t >= hitT - 0.09f)
                {
                    whooshed = true;
                    CombatAudio.Whoosh(transform.position + Vector3.up, m.kind != HitKind.Light);
                }
                Warp(m, target, hitT - t, range);
                yield return null;
            }

            Resolve(m, target, range);

            // Recovery: the next strike or a dodge may cancel shortly after impact.
            float cancelT = hitT + Mathf.Min(0.12f, (endT - hitT) * 0.3f);
            float releaseT = endT * 0.86f;
            while (t < releaseT)
            {
                t += Time.deltaTime;
                if (t >= cancelT) cancelOpen = true;
                if (ctrl != null && t > endT * 0.6f && ctrl.WishDirection.sqrMagnitude > 0.01f) break;
                yield return null;
            }

            acting = false;
            cancelOpen = false;
            lastActionEnd = Time.time;
            if (ctrl != null) ctrl.InputLocked = false;
            if (animated && buffered == Act.None && driver.StateTime(m.id) >= 0f)
                driver.ReturnToLocomotion(0.22f);
            routine = null;
        }

        /// <summary>Closes the gap so the limb arrives at the target exactly on the impact frame.</summary>
        void Warp(Move m, IHitReceiver target, float remaining, float range)
        {
            if (ctrl == null) return;
            if (target != null && target.IsAlive)
            {
                Vector3 to = CombatTargets.Flat(target.transform.position - transform.position);
                FaceTowards(target.transform.position, 1080f);
                float gap = to.magnitude - target.Radius - range * 0.82f;
                float speed = remaining > 0.02f ? Mathf.Clamp(gap / remaining, 0f, m.lunge / 0.25f) : 0f;
                if (gap > m.lunge + range) speed = Mathf.Min(speed, m.lunge / Mathf.Max(remaining, 0.1f));
                ctrl.SetForcedVelocity(to.normalized * speed);
            }
            else
            {
                ctrl.SetForcedVelocity(transform.forward * Mathf.Min(2.5f, m.lunge));
            }
        }

        void Resolve(Move m, IHitReceiver aimed, float range)
        {
            Vector3 origin = transform.position;
            Vector3 fwd = transform.forward;
            scratch.Clear();
            foreach (var t in CombatTargets.All)
            {
                if (t == null || !t.IsAlive) continue;
                Vector3 to = CombatTargets.Flat(t.transform.position - origin);
                float d = to.magnitude - t.Radius;
                bool inside = m.aoe
                    ? d <= m.radius
                    : d <= range && (d < 0.4f || Vector3.Angle(fwd, to) < 62f);
                if (inside) scratch.Add(t);
            }
            if (!m.aoe && scratch.Count > 2)
            {
                scratch.Sort((a, b) =>
                    (a.transform.position - origin).sqrMagnitude.CompareTo((b.transform.position - origin).sqrMagnitude));
                scratch.RemoveRange(2, scratch.Count - 2);
            }

            float mult = 1f;
            if (Time.time < critUntil) mult *= 1.6f;
            if (RupturaController.Instance != null && RupturaController.Instance.IsActive) mult *= 2f;

            bool connected = false;
            foreach (var t in scratch)
            {
                Vector3 to = CombatTargets.Flat(t.transform.position - origin);
                Vector3 dir = to.sqrMagnitude > 0.001f ? to.normalized : fwd;
                Vector3 point = t.transform.position + Vector3.up * HitHeight(m) - dir * t.Radius * 0.7f;
                t.ReceiveHit(new HitInfo
                {
                    damage = m.damage * mult,
                    kind = m.kind,
                    point = point,
                    direction = dir,
                    attacker = gameObject,
                });
                feel?.OnHitConnect(point, m.kind);
                connected = true;
            }

            // Legacy damageables (BERMA lab boss, old guards) that are not hit receivers.
            var center = origin + fwd * 1.1f + Vector3.up;
            foreach (var hit in Physics.OverlapSphere(center, m.aoe ? m.radius : range * 0.6f, enemyMask))
            {
                if (hit.GetComponentInParent<KryptonController>() != null) continue;
                var dmg = hit.GetComponentInParent<IDamageable>();
                if (dmg == null || dmg is IHitReceiver || (Object)dmg == this) continue;
                dmg.TakeDamage(m.damage * mult, m.kind != HitKind.Light);
                feel?.OnHitConnect(hit.ClosestPoint(center), m.kind);
                connected = true;
            }

            if (connected)
            {
                comboHits = Time.time - lastHitTime < 2.2f ? comboHits + 1 : 1;
                lastHitTime = Time.time;
                critUntil = 0f;
            }
        }

        static float HitHeight(Move m)
        {
            switch (m.id)
            {
                case "kick_low":
                case "leg_sweep": return 0.4f;
                case "kick_front":
                case "knee":
                case "kick_spinback": return 1.0f;
                default: return 1.45f;
            }
        }

        // ------------------------------------------------------------------ dodge

        void TryDodge()
        {
            if (dodging || Time.time - lastDodge < dodgeCooldown) return;
            if (stunned && Time.time - actionStarted < 0.3f) return;
            if (acting && !cancelOpen && Time.time - actionStarted > 0.12f) return;
            if (routine != null) StopCoroutine(routine);
            if (blocking) EndBlock();
            acting = stunned = false;
            routine = StartCoroutine(DodgeRoutine());
        }

        IEnumerator DodgeRoutine()
        {
            dodging = true;
            lastDodge = Time.time;
            if (ctrl != null) ctrl.InputLocked = true;
            feel?.OnDodge();

            Vector3 dir = ctrl != null && ctrl.WishDirection.sqrMagnitude > 0.01f ? ctrl.WishDirection : -transform.forward;
            if (LockTarget != null) FaceTowards(LockTarget.transform.position, 99999f);
            Vector3 local = transform.InverseTransformDirection(dir);

            string state;
            float distance, duration;
            bool faceDir = false;
            if (local.z > 0.55f) { state = "roll"; distance = 5.2f; duration = 0.6f; faceDir = true; }
            else if (local.z < -0.55f) { state = "dodge_back"; distance = 3.8f; duration = 0.42f; }
            else { state = local.x >= 0f ? "dodge_right" : "dodge_left"; distance = 3.9f; duration = 0.4f; }
            if (faceDir) transform.rotation = Quaternion.LookRotation(CombatTargets.Flat(dir).normalized);

            float len = driver != null ? driver.Length(state == "dodge_left" ? "dodge_right" : state) : 0f;
            float rate = len > 0.1f ? Mathf.Clamp(len / (duration * 1.35f), 0.8f, 2.4f) : 1.3f;
            if (!(ActionAnimator && driver.Play(state, 0.05f, rate)) && driver != null && !ActionAnimator)
                LegacyDodgeTrigger();
            CombatAudio.Whoosh(transform.position + Vector3.up * 0.8f, true);

            float t = 0f;
            float peak = 2f * distance / duration;
            while (t < duration)
            {
                t += Time.deltaTime;
                iFrames = t >= iFrameStart && t <= iFrameEnd;
                float v = peak * Mathf.Clamp01(1f - t / duration);
                ctrl?.SetForcedVelocity(dir * v);
                yield return null;
            }
            iFrames = false;
            dodging = false;
            if (ctrl != null) ctrl.InputLocked = false;
            lastActionEnd = Time.time;
            if (ActionAnimator && buffered == Act.None) driver.ReturnToLocomotion(0.2f);
            routine = null;
        }

        float perfectAwardedFor = -9f;

        /// <summary>An enemy swing just whiffed close by: a fresh dodge earns the perfect-dodge reward.</summary>
        public void NearMiss()
        {
            if (dodging && Time.time - lastDodge < 0.45f && perfectAwardedFor != lastDodge)
                PerfectDodge();
        }

        void PerfectDodge()
        {
            if (perfectAwardedFor == lastDodge) return;
            perfectAwardedFor = lastDodge;
            feel?.SlowMo(0.22f, 0.6f);
            AfterimageEffect.SpawnGhosts(gameObject, 6);
            critUntil = Time.time + 2.5f;
            Flash("PERFECT DODGE");
        }

        // ------------------------------------------------------------------ block / parry

        void StartBlock()
        {
            blocking = true;
            blockStart = Time.time;
            if (ctrl != null) { ctrl.InputLocked = true; ctrl.SpeedScale = 0.25f; }
            if (ActionAnimator) driver.Play("block", 0.06f, 1.6f);
            StartCoroutine(HoldGuard());
        }

        IEnumerator HoldGuard()
        {
            yield return new WaitForSeconds(0.16f);
            if (blocking && ActionAnimator && driver.StateTime("block") >= 0f) driver.SetRate(0f);
        }

        void EndBlock()
        {
            blocking = false;
            if (ctrl != null) { ctrl.InputLocked = false; ctrl.SpeedScale = 1f; }
            if (ActionAnimator) driver.ReturnToLocomotion(0.18f);
        }

        public enum Defense { None, Blocked, Negated }

        /// <summary>Called by PlayerHealth before damage lands. Blocked reduces the damage in place.</summary>
        public Defense Defend(ref HitInfo hit)
        {
            if (IsInvulnerable)
            {
                if (dodging) PerfectDodge();
                return Defense.Negated;
            }
            if (!blocking || hit.unblockable) return Defense.None;
            Vector3 from = hit.attacker != null ? hit.attacker.transform.position - transform.position : -hit.direction;
            if (Vector3.Dot(transform.forward, CombatTargets.Flat(from).normalized) < 0.2f) return Defense.None;

            Vector3 spark = transform.position + Vector3.up * 1.35f + transform.forward * 0.45f;
            if (Time.time - blockStart <= parryWindow)
            {
                var receiver = hit.attacker != null ? hit.attacker.GetComponent<IHitReceiver>() : null;
                receiver?.OnParried();
                CombatAudio.Parry(spark);
                CombatFeel.SparkBurst(spark, new Color(1f, 0.85f, 0.3f), 40);
                feel?.HitStop(0.11f);
                feel?.SlowMo(0.35f, 0.35f);
                critUntil = Time.time + 2f;
                Flash("PARRY");
                return Defense.Negated;
            }
            hit.damage *= blockDamageScale;
            CombatAudio.Block(spark);
            CombatFeel.SparkBurst(spark, new Color(0.3f, 0.9f, 1f), 16);
            feel?.Shake(0.12f);
            StartCoroutine(Knockback(-transform.forward, 3f, 0.18f, false));
            return Defense.Blocked;
        }

        /// <summary>Hit reaction after damage was applied (interrupts whatever Krypton was doing).</summary>
        public void OnHurt(HitInfo hit)
        {
            if (routine != null) StopCoroutine(routine);
            if (blocking) EndBlock();
            acting = dodging = false;
            cancelOpen = false;
            routine = StartCoroutine(HurtRoutine(hit));
        }

        IEnumerator HurtRoutine(HitInfo hit)
        {
            stunned = true;
            actionStarted = Time.time;
            if (ctrl != null) ctrl.InputLocked = true;
            Vector3 push = CombatTargets.Flat(hit.direction).sqrMagnitude > 0.01f ? CombatTargets.Flat(hit.direction).normalized : -transform.forward;
            if (hit.attacker != null) FaceTowards(hit.attacker.transform.position, 99999f);

            if (hit.kind == HitKind.Knockdown || hit.kind == HitKind.Finisher)
            {
                bool anim = ActionAnimator && driver.Play("knockdown", 0.05f, 1.15f);
                float down = anim ? driver.Length("knockdown") / 1.15f : 0.8f;
                yield return Knockback(push, 7f, Mathf.Min(0.45f, down * 0.5f), true);
                yield return new WaitForSeconds(Mathf.Max(0.1f, down - 0.45f) + 0.25f);
                CombatAudio.BodyFall(transform.position);
                iFrames = true;
                if (ActionAnimator && driver.Play("getup", 0.12f, 1.35f))
                    yield return new WaitForSeconds(driver.Length("getup") / 1.35f * 0.8f);
                iFrames = false;
            }
            else
            {
                string state = hit.kind == HitKind.Heavy ? (Random.value < 0.5f ? "hit_stomach" : "hit_head") : "hit_head_light";
                if (ActionAnimator) driver.Play(state, 0.05f, 1.25f);
                else driver?.PlayHit();
                float stun = hit.kind == HitKind.Heavy ? 0.55f : 0.3f;
                yield return Knockback(push, hit.kind == HitKind.Heavy ? 4.5f : 2.2f, 0.2f, true);
                yield return new WaitForSeconds(stun - 0.2f);
            }

            stunned = false;
            if (ctrl != null) ctrl.InputLocked = false;
            lastActionEnd = Time.time;
            if (ActionAnimator) driver.ReturnToLocomotion(0.2f);
            routine = null;
        }

        IEnumerator Knockback(Vector3 dir, float speed, float duration, bool owned)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                ctrl?.SetForcedVelocity(dir * speed * (1f - t / duration));
                yield return null;
            }
        }

        // ------------------------------------------------------------------ lock-on

        void ToggleLock()
        {
            if (LockTarget != null) { LockTarget = null; return; }
            var cam = Camera.main;
            Vector3 aim = cam != null ? cam.transform.forward : transform.forward;
            LockTarget = CombatTargets.Pick(transform.position, aim, lockRange, 60f)
                         ?? CombatTargets.Pick(transform.position, transform.forward, lockRange, 180f);
        }

        void UpdateLock()
        {
            if (LockTarget == null) return;
            if (!LockTarget.IsAlive || (Object)(LockTarget as Component) == null
                || (LockTarget.transform.position - transform.position).sqrMagnitude > lockRange * lockRange * 1.4f)
            {
                // Chain to the next foe so the fight keeps flowing.
                var next = CombatTargets.Pick(transform.position, transform.forward, 10f, 180f);
                LockTarget = next;
            }
        }

        void FaceTowards(Vector3 worldPos, float degPerSec)
        {
            Vector3 to = CombatTargets.Flat(worldPos - transform.position);
            if (to.sqrMagnitude < 0.0004f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to.normalized), degPerSec * Time.deltaTime);
        }

        // ------------------------------------------------------------------ legacy + HUD

        void LegacyTrigger(Move m)
        {
            var anim = GetComponentInChildren<Animator>();
            if (anim == null || anim.runtimeAnimatorController == null) return;
            foreach (var p in anim.parameters)
                if (p.name == (m.kind == HitKind.Light ? "Attack" : "AttackHeavy")) { anim.SetTrigger(p.nameHash); break; }
        }

        void LegacyDodgeTrigger()
        {
            var anim = GetComponentInChildren<Animator>();
            if (anim == null || anim.runtimeAnimatorController == null) return;
            foreach (var p in anim.parameters)
                if (p.name == "Dodge") { anim.SetTrigger(p.nameHash); break; }
        }

        void Flash(string text)
        {
            flashText = text;
            perfectFlashUntil = Time.unscaledTime + 0.9f;
        }

        GUIStyle comboStyle, flashStyle;

        void OnGUI()
        {
            if (comboStyle == null)
            {
                comboStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleRight };
                flashStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            int hits = ComboHits;
            if (hits >= 2)
            {
                float a = Mathf.Clamp01(2.2f - (Time.time - lastHitTime));
                var r = new Rect(Screen.width - 330, Screen.height * 0.42f, 300, 50);
                comboStyle.normal.textColor = new Color(0f, 0f, 0f, 0.6f * a);
                GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), hits + " HITS", comboStyle);
                comboStyle.normal.textColor = new Color(1f, 0.85f, 0.2f, a);
                GUI.Label(r, hits + " HITS", comboStyle);
            }
            if (Time.unscaledTime < perfectFlashUntil && !string.IsNullOrEmpty(flashText))
            {
                float a = Mathf.Clamp01((perfectFlashUntil - Time.unscaledTime) * 2f);
                flashStyle.normal.textColor = new Color(0.3f, 1f, 1f, a);
                GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 40), flashText, flashStyle);
            }
            if (LockTarget != null && Camera.main != null)
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(LockTarget.transform.position + Vector3.up * 1.2f);
                if (sp.z > 0f)
                {
                    flashStyle.normal.textColor = new Color(1f, 0.25f, 0.4f, 0.9f);
                    GUI.Label(new Rect(sp.x - 20, Screen.height - sp.y - 20, 40, 40), "◇", flashStyle);
                }
            }
        }
    }

    public interface IDamageable
    {
        void TakeDamage(float amount, bool heavy);
    }
}
