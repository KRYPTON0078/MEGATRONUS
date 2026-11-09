using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cypher.Player;
using Cypher.Systems;

namespace Cypher.Combat
{
    public enum MonsterArchetype { Swarmer, Brute, Leaper, Warden, Shield, Ranged, Curator }

    [System.Serializable]
    public class MonsterAttack
    {
        public string state;
        public float damage = 10f;
        public HitKind kind = HitKind.Light;
        public float range = 2f;
        public float hitTime = 0.5f;
        public float length = 1.2f;
        public float cooldown = 2f;
        public bool aoe;
        public float aoeRadius = 3f;
        /// <summary>Leap attacks start from this far out and travel to the player.</summary>
        public float minRange;
        public bool leap;
        public bool unblockable;
        public int minPhase = 1;
        public float weight = 1f;
        /// <summary>Throws burning pages on the impact frame instead of striking (range = max throw distance).</summary>
        public bool projectile;
        public int projectiles = 1;
    }

    /// <summary>
    /// Shared brain for the Selo's creatures. Chase, then circle until an attack token frees up (never
    /// more than two swinging at once), telegraph (the seal glow flares), strike on the clip's impact
    /// frame, recover. Reactions scale with hit weight: flinch, stagger, knockdown and get-up; brutes and
    /// the Warden have hyper-armour while swinging. Death is a ragdoll launched by the killing blow.
    /// The Warden adds three phases (roar transitions, enrage) and a boss bar.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class MonsterBrain : MonoBehaviour, IHitReceiver, IDamageable
    {
        public MonsterArchetype archetype;
        public string displayName = "HOLLOWED";
        public float maxHp = 55f;
        public float runSpeed = 5.4f;
        public float walkSpeed = 1.3f;
        public float engageRadius = 3.6f;
        public float radius = 0.45f;
        public float staggerThreshold = 140f;
        public MonsterAttack[] attacks = new MonsterAttack[0];

        [Header("Clip lengths (seconds, baked by the builder)")]
        public float hitLength = 0.6f;
        public float hitBigLength = 1.0f;
        public float knockdownLength = 1.6f;
        public float getupLength = 2.0f;
        public float roarLength = 2.5f;
        public bool hasGetup;
        public bool hasWalk;

        [Header("Look")]
        public Color glow = new Color(0.85f, 0.2f, 1f);

        [Header("Guard")]
        /// <summary>Carries a door shield (child "DoorShield"): frontal hits glance off unless they knock down.</summary>
        public bool shielded;

        enum State { Spawning, Chase, Circle, Attack, Flinch, Stagger, Downed, Roar, Dead }

        public event System.Action<MonsterBrain> Died;
        public event System.Action<int> PhaseChanged;

        public bool IsAlive => state != State.Dead && hp > 0f;
        public bool IsDowned => state == State.Downed;
        public bool IsStaggered => state == State.Stagger;
        /// <summary>Mid wind-up of a swing that is about to land (the glow is flaring).</summary>
        public bool IsWindingUp => state == State.Attack && telegraph > 0.55f;
        public float HpFraction => Mathf.Clamp01(hp / maxHp);
        public float Radius => radius;
        public int Phase { get; private set; } = 1;
        public bool IsBoss => archetype == MonsterArchetype.Warden || archetype == MonsterArchetype.Curator;
        bool Armored => archetype == MonsterArchetype.Brute || archetype == MonsterArchetype.Shield;
        static float lastGuardHint = -99f;

        static readonly List<MonsterBrain> living = new List<MonsterBrain>();
        static readonly HashSet<MonsterBrain> tokens = new HashSet<MonsterBrain>();
        const int MaxTokens = 2;

        State state = State.Spawning;
        float hp;
        CharacterController cc;
        Animator anim;
        Transform model;
        Transform player;
        PlayerHealth playerHp;
        KryptonCombat playerCombat;
        Light sealLight;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        float flashUntil;
        float telegraph;
        float verticalVelocity;
        float stateUntil;
        float circleSign = 1f;
        float nextCircleFlip;
        float damageSinceStagger;
        float lastDamaged = -99f;
        int lightHitsWhileArmored;
        readonly Dictionary<MonsterAttack, float> ready = new Dictionary<MonsterAttack, float>();
        Coroutine action;
        Vector3 knock;
        float rateScale = 1f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int LocoHash = Animator.StringToHash("Locomotion");

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            anim = GetComponentInChildren<Animator>();
            model = anim != null ? anim.transform : transform;
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            foreach (var l in GetComponentsInChildren<Light>())
                if (l.name == "SealGlow") sealLight = l;
            hp = maxHp;
            circleSign = Random.value < 0.5f ? -1f : 1f;
        }

        void OnEnable()
        {
            CombatTargets.Register(this);
            living.Add(this);
        }

        void OnDisable()
        {
            CombatTargets.Unregister(this);
            living.Remove(this);
            tokens.Remove(this);
        }

        /// <summary>Claws up out of the ground, roars, then hunts.</summary>
        public void Rise(float seconds)
        {
            StartCoroutine(RiseRoutine(seconds));
        }

        IEnumerator RiseRoutine(float seconds)
        {
            state = State.Spawning;
            cc.enabled = false;
            Vector3 basePos = model.localPosition;
            model.localPosition = basePos + Vector3.down * 2.2f;
            Play("roar", 0.05f, 1f);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                model.localPosition = Vector3.Lerp(basePos + Vector3.down * 2.2f, basePos, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            model.localPosition = basePos;
            cc.enabled = true;
            yield return new WaitForSeconds(Mathf.Max(0f, roarLength * 0.6f - seconds));
            state = State.Chase;
            ToLocomotion(0.25f);
        }

        void FindPlayer()
        {
            if (player != null) return;
            var k = FindAnyObjectByType<KryptonController>();
            if (k == null) return;
            player = k.transform;
            playerHp = k.GetComponent<PlayerHealth>();
            playerCombat = k.GetComponent<KryptonCombat>();
        }

        void Update()
        {
            UpdateLook();
            if (state == State.Dead) return;
            FindPlayer();

            Vector3 move = Vector3.zero;
            float animSpeed = 0f;

            if (player != null && state != State.Spawning)
            {
                Vector3 to = CombatTargets.Flat(player.position - transform.position);
                float dist = to.magnitude;
                bool playerDown = playerHp != null && playerHp.IsDead;

                switch (state)
                {
                    case State.Chase:
                    case State.Circle:
                        if (playerDown)
                        {
                            Face(to, 120f);
                            break;
                        }
                        var pick = PickAttack(dist);
                        if (pick != null && (IsBoss || pick.leap || pick.projectile || TryToken()))
                        {
                            if (dist <= pick.range * 0.95f || pick.leap || pick.projectile)
                            {
                                action = StartCoroutine(AttackRoutine(pick));
                                break;
                            }
                            move = to.normalized * runSpeed;
                            animSpeed = runSpeed;
                            state = State.Chase;
                        }
                        else if (dist > engageRadius + 0.6f)
                        {
                            move = to.normalized * runSpeed;
                            animSpeed = runSpeed;
                            state = State.Chase;
                        }
                        else
                        {
                            // Wait for an opening: circle at fighting distance, facing Krypton.
                            state = State.Circle;
                            if (Time.time > nextCircleFlip)
                            {
                                nextCircleFlip = Time.time + Random.Range(1.5f, 3.5f);
                                if (Random.value < 0.4f) circleSign = -circleSign;
                            }
                            Vector3 tangent = Vector3.Cross(Vector3.up, to.normalized) * circleSign;
                            float keep = Mathf.Clamp(dist - engageRadius, -1f, 1f);
                            move = (tangent + to.normalized * keep).normalized * walkSpeed;
                            animSpeed = hasWalk ? walkSpeed : 0f;
                            if (!hasWalk) move *= 0.5f;
                        }
                        Face(move.sqrMagnitude > 0.01f && state == State.Chase ? move : to, 360f);
                        break;
                    case State.Flinch:
                    case State.Stagger:
                    case State.Downed:
                    case State.Roar:
                        if (Time.time >= stateUntil && action == null)
                        {
                            state = State.Chase;
                            ToLocomotion(0.25f);
                        }
                        break;
                }
            }

            move += Separation();
            move += knock;
            knock = Vector3.MoveTowards(knock, Vector3.zero, 18f * Time.deltaTime);

            if (cc.enabled)
            {
                verticalVelocity = cc.isGrounded ? -2f : verticalVelocity - 25f * Time.deltaTime;
                cc.Move((move + Vector3.up * verticalVelocity) * Time.deltaTime);
            }
            if (anim != null && state != State.Attack)
                anim.SetFloat(SpeedHash, animSpeed, 0.12f, Time.deltaTime);
        }

        Vector3 Separation()
        {
            Vector3 push = Vector3.zero;
            foreach (var other in living)
            {
                if (other == this || other.state == State.Dead) continue;
                Vector3 d = CombatTargets.Flat(transform.position - other.transform.position);
                float min = radius + other.radius + 0.3f;
                if (d.sqrMagnitude < min * min && d.sqrMagnitude > 1e-4f)
                    push += d.normalized * (min - d.magnitude) * 4f;
            }
            if (player != null)
            {
                Vector3 d = CombatTargets.Flat(transform.position - player.position);
                float min = radius + 0.55f;
                if (d.sqrMagnitude < min * min && d.sqrMagnitude > 1e-4f)
                    push += d.normalized * (min - d.magnitude) * 6f;
            }
            return push;
        }

        bool TryToken()
        {
            if (tokens.Contains(this)) return true;
            tokens.RemoveWhere(t => t == null || !t.IsAlive);
            if (tokens.Count >= MaxTokens) return false;
            tokens.Add(this);
            return true;
        }

        void ReleaseToken() => tokens.Remove(this);

        MonsterAttack PickAttack(float dist)
        {
            float total = 0f;
            MonsterAttack chosen = null;
            foreach (var a in attacks)
            {
                if (a == null || a.minPhase > Phase) continue;
                if (ready.TryGetValue(a, out float at) && Time.time < at) continue;
                if (a.leap || a.projectile ? (dist < a.minRange || dist > a.range) : dist > engageRadius + 1.5f) continue;
                // Weighted pick, leaps favoured whenever they are in range.
                float w = a.weight * (a.leap ? 3f : 1f);
                total += w;
                if (Random.value * total <= w) chosen = a;
            }
            return chosen;
        }

        IEnumerator AttackRoutine(MonsterAttack a)
        {
            state = State.Attack;
            ready[a] = Time.time + a.cooldown * Random.Range(0.85f, 1.25f) / rateScale;
            float rate = rateScale * (a.leap ? 1f : Random.Range(0.95f, 1.08f));
            Play(a.state, 0.1f, rate);
            float hitT = a.hitTime / rate;
            float endT = a.length / rate;

            Vector3 leapFrom = transform.position, leapTo = transform.position;
            if (a.leap && player != null)
            {
                var pc = player.GetComponent<KryptonController>();
                Vector3 lead = pc != null ? player.forward * pc.CurrentPlanarSpeed * 0.25f : Vector3.zero;
                Vector3 aim = player.position + lead;
                Vector3 dir = CombatTargets.Flat(aim - transform.position);
                leapTo = transform.position + dir.normalized * Mathf.Max(0f, dir.magnitude - 1.2f);
            }

            float t = 0f;
            while (t < hitT)
            {
                t += Time.deltaTime;
                telegraph = Mathf.Clamp01(t / Mathf.Max(0.15f, hitT * 0.8f));
                if (player != null)
                {
                    Vector3 to = CombatTargets.Flat(player.position - transform.position);
                    // Track early, commit late: the last 30% of the wind-up is dodgeable.
                    if (t < hitT * 0.7f) Face(to, IsBoss ? 200f : 300f);
                    if (a.leap)
                    {
                        Vector3 p = Vector3.Lerp(leapFrom, leapTo, Mathf.SmoothStep(0f, 1f, t / hitT));
                        if (cc.enabled) cc.Move(CombatTargets.Flat(p - transform.position));
                    }
                    else if (to.magnitude > a.range * 0.7f && t < hitT * 0.8f && cc.enabled)
                    {
                        cc.Move(to.normalized * Mathf.Min(runSpeed, (to.magnitude - a.range * 0.7f) / Mathf.Max(0.05f, hitT - t)) * Time.deltaTime);
                    }
                }
                yield return null;
            }
            telegraph = 0f;
            Strike(a);

            while (t < endT * 0.92f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            ReleaseToken();
            action = null;
            if (state == State.Attack)
            {
                state = State.Chase;
                ToLocomotion(0.2f);
            }
        }

        void Strike(MonsterAttack a)
        {
            if (player == null || playerHp == null || playerHp.IsDead) return;
            Vector3 to = CombatTargets.Flat(player.position - transform.position);
            float dist = to.magnitude;

            if (a.projectile)
            {
                Vector3 from = transform.position + Vector3.up * (cc.height * 0.7f) + transform.forward * (radius + 0.4f);
                Vector3 aim = player.position + Vector3.up * 1.2f - from;
                int n = Mathf.Max(1, a.projectiles);
                for (int i = 0; i < n; i++)
                {
                    float spread = n == 1 ? 0f : Mathf.Lerp(-18f, 18f, i / (float)(n - 1));
                    PageProjectile.Launch(from, Quaternion.Euler(0f, spread, 0f) * aim, a.damage, gameObject, glow, heavy: IsBoss);
                }
                CombatAudio.Whoosh(from, IsBoss);
                return;
            }
            bool inRange = a.aoe || a.leap
                ? dist <= a.aoeRadius
                : dist <= a.range + 0.35f && Vector3.Angle(transform.forward, to) < 70f;

            if (a.aoe || a.leap)
            {
                CombatAudio.Slam(transform.position);
                CombatFeel.SparkBurst(transform.position + Vector3.up * 0.2f, new Color(0.8f, 0.2f, 1f), IsBoss ? 70 : 35);
                CombatFeel.Instance?.Shake(IsBoss ? 0.55f : 0.3f);
                Shockwave(transform.position, a.aoeRadius);
            }

            if (inRange)
            {
                playerHp.TakeHit(new HitInfo
                {
                    damage = a.damage,
                    kind = a.kind,
                    point = player.position + Vector3.up * 1.3f,
                    direction = to.sqrMagnitude > 0.01f ? to.normalized : transform.forward,
                    attacker = gameObject,
                    unblockable = a.unblockable,
                });
            }
            else if (playerCombat != null && dist < a.range + 4f)
            {
                playerCombat.NearMiss();
            }
            if (!a.aoe && !a.leap) CombatAudio.Whoosh(transform.position + Vector3.up * 1.2f, IsBoss);
        }

        // ------------------------------------------------------------------ getting hit

        public void TakeDamage(float amount, bool heavy) =>
            ReceiveHit(new HitInfo { damage = amount, kind = heavy ? HitKind.Heavy : HitKind.Light, point = transform.position + Vector3.up, direction = -transform.forward });

        public void ReceiveHit(HitInfo hit)
        {
            if (!IsAlive) return;
            float dmg = hit.damage;
            if (hit.kind == HitKind.Finisher)
                dmg = IsBoss ? maxHp * 0.12f : hp + 1f;
            if (state == State.Stagger && IsBoss) dmg *= 1.5f;
            if (state == State.Spawning || state == State.Roar && IsBoss) dmg *= 0.25f;
            if (GuardBlocks(hit))
                return;

            hp -= dmg;
            lastDamaged = Time.time;
            flashUntil = Time.time + 0.08f;
            Ichor(hit.point, hit.direction, hit.kind);

            if (hp <= 0f)
            {
                Die(hit);
                return;
            }

            if (IsBoss) UpdatePhase();
            if (state == State.Roar || state == State.Spawning) return;

            if (IsBoss)
            {
                damageSinceStagger += dmg;
                if (damageSinceStagger >= staggerThreshold || hit.kind == HitKind.Finisher)
                {
                    damageSinceStagger = 0f;
                    React("hit_big", Mathf.Max(2.2f, hitBigLength), State.Stagger, hit.direction * 2f);
                    MissionManager.Instance?.ShowBanner("STAGGERED", "Finisher [F] - it takes extra damage!", 2f, new Color(1f, 0.9f, 0.3f));
                }
                return;
            }

            bool armored = Armored && state == State.Attack;
            if (armored)
            {
                if (hit.kind == HitKind.Light || ++lightHitsWhileArmored < 3) return;
                lightHitsWhileArmored = 0;
            }

            switch (hit.kind)
            {
                case HitKind.Light:
                    if (Armored) { knock += hit.direction * 1.2f; return; }
                    React("hit", hitLength * 0.8f, State.Stagger, hit.direction * 3f, staggerFlag: false);
                    break;
                case HitKind.Heavy:
                    React("hit_big", hitBigLength * 0.85f, State.Stagger, hit.direction * (Armored ? 3f : 6f));
                    break;
                default:
                    if (Armored)
                        React("hit_big", hitBigLength, State.Stagger, hit.direction * 6f);
                    else
                        StartAction(KnockdownRoutine(hit.direction));
                    break;
            }
        }

        /// <summary>
        /// Door shield: hits from the front glance off while it is guarding. Knockdown kicks break the guard
        /// (a long stagger), finishers and hits from behind or mid-swing go through.
        /// </summary>
        bool GuardBlocks(HitInfo hit)
        {
            if (!shielded || hit.kind == HitKind.Finisher) return false;
            if (state == State.Attack || state == State.Stagger || state == State.Downed || state == State.Spawning) return false;
            if (Vector3.Angle(transform.forward, -CombatTargets.Flat(hit.direction)) > 75f) return false;

            CombatAudio.Block(hit.point);
            CombatFeel.SparkBurst(hit.point, new Color(1f, 0.85f, 0.4f), 16);
            knock += CombatTargets.Flat(hit.direction).normalized * 1.5f;
            if (hit.kind == HitKind.Knockdown)
            {
                React("hit_big", Mathf.Max(1.8f, hitBigLength * 1.3f), State.Stagger, hit.direction * 3f);
                MissionManager.Instance?.ShowBanner("GUARD BROKEN", "Punish it now!", 1.6f, new Color(1f, 0.9f, 0.3f));
            }
            else if (Time.time - lastGuardHint > 20f)
            {
                lastGuardHint = Time.time;
                MissionManager.Instance?.ShowBanner("SHIELDED", "Get behind it, wait for its swing, or break the guard with a heavy kick.", 3f, new Color(1f, 0.85f, 0.4f));
            }
            return true;
        }

        /// <summary>The Curator throws its door away when it starts to lose.</summary>
        void DropShield()
        {
            shielded = false;
            var door = transform.Find("Model") is Transform m ? FindDeep(m, "DoorShield") : null;
            if (door == null) return;
            door.SetParent(null, true);
            var col = door.gameObject.AddComponent<BoxCollider>();
            col.size = Vector3.one;
            var rb = door.gameObject.AddComponent<Rigidbody>();
            rb.mass = 40f;
            rb.AddForce((Vector3.up * 3f - transform.forward * 4f) * rb.mass, ForceMode.Impulse);
            rb.AddTorque(Random.onUnitSphere * 30f, ForceMode.Impulse);
            Destroy(door.gameObject, 10f);
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void React(string clip, float seconds, State s, Vector3 push, bool staggerFlag = true)
        {
            StopAction();
            state = staggerFlag ? s : State.Flinch;
            stateUntil = Time.time + seconds;
            knock += push;
            Play(clip, 0.05f, 1.1f);
        }

        IEnumerator KnockdownRoutine(Vector3 dir)
        {
            state = State.Downed;
            stateUntil = float.MaxValue;
            knock += dir * 9f;
            Play("knockdown", 0.05f, 1.15f);
            float down = knockdownLength / 1.15f;
            yield return new WaitForSeconds(down * 0.55f);
            CombatAudio.BodyFall(transform.position);
            yield return new WaitForSeconds(down * 0.45f + 0.6f);
            if (!IsAlive) yield break;
            if (hasGetup)
            {
                Play("getup", 0.15f, 1.3f);
                yield return new WaitForSeconds(getupLength / 1.3f * 0.85f);
            }
            action = null;
            stateUntil = Time.time;
            state = State.Stagger;
        }

        public void OnParried()
        {
            if (!IsAlive) return;
            ReleaseToken();
            if (IsBoss)
            {
                damageSinceStagger += staggerThreshold * 0.45f;
                React("hit_big", hitBigLength * 0.8f, State.Stagger, -transform.forward * 3f);
                return;
            }
            React("hit_big", Mathf.Max(1.4f, hitBigLength), State.Stagger, -transform.forward * 4f);
        }

        void UpdatePhase()
        {
            int p = HpFraction > 0.66f ? 1 : HpFraction > 0.33f ? 2 : 3;
            if (p <= Phase) return;
            Phase = p;
            rateScale = p == 3 ? 1.22f : 1.08f;
            runSpeed *= p == 3 ? 1.2f : 1.05f;
            if (p == 3) glow = new Color(1f, 0.15f, 0.1f);
            if (p >= 2 && archetype == MonsterArchetype.Curator && shielded) DropShield();
            StopAction();
            state = State.Roar;
            stateUntil = Time.time + roarLength;
            Play("roar", 0.1f, 1f);
            CombatAudio.Slam(transform.position);
            Shockwave(transform.position, 6f);
            if (player != null && CombatTargets.Flat(player.position - transform.position).magnitude < 6f)
                player.GetComponent<KryptonController>()?.SetForcedVelocity(CombatTargets.Flat(player.position - transform.position).normalized * 9f);
            PhaseChanged?.Invoke(p);
        }

        void Die(HitInfo hit)
        {
            StopAction();
            state = State.Dead;
            hp = 0f;
            CombatTargets.Unregister(this);
            living.Remove(this);
            Died?.Invoke(this);
            EssenceWallet.Instance?.AddUnbanked(archetype switch
            {
                MonsterArchetype.Curator => 60,
                MonsterArchetype.Warden => 40,
                MonsterArchetype.Brute => 12,
                MonsterArchetype.Shield => 10,
                MonsterArchetype.Ranged => 7,
                _ => 5,
            });
            NightFeedClout.Instance?.AddClout(IsBoss ? 20 : 2);

            float force = hit.kind == HitKind.Light ? 3f : hit.kind == HitKind.Heavy ? 6f : hit.kind == HitKind.Knockdown ? 9f : 12f;
            if (IsBoss) force *= 0.4f;
            var rag = GetComponent<KryptonRagdoll>();
            bool limp = rag != null && rag.Activate(CombatTargets.Flat(hit.direction).normalized * force + Vector3.up * force * 0.35f);
            if (!limp)
            {
                cc.enabled = false;
                Play("death", 0.08f, 1f);
            }
            if (sealLight != null) sealLight.enabled = false;
            StartCoroutine(Dissolve());
        }

        IEnumerator Dissolve()
        {
            yield return new WaitForSeconds(IsBoss ? 7f : 4.5f);
            CombatFeel.SparkBurst(transform.position + Vector3.up * 0.5f, glow, 30);
            float t = 0f;
            var bodies = GetComponentsInChildren<Rigidbody>();
            foreach (var b in bodies) b.isKinematic = true;
            Vector3 start = model.position;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                model.position = start + Vector3.down * t * 0.6f;
                yield return null;
            }
            Destroy(gameObject);
        }

        void StartAction(IEnumerator routine)
        {
            StopAction();
            action = StartCoroutine(routine);
        }

        void StopAction()
        {
            if (action != null) StopCoroutine(action);
            action = null;
            telegraph = 0f;
            ReleaseToken();
        }

        // ------------------------------------------------------------------ helpers

        void Face(Vector3 dir, float degPerSec)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir.normalized), degPerSec * Time.deltaTime);
        }

        void Play(string clip, float fade, float rate)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            int h = Animator.StringToHash(clip);
            if (!anim.HasState(0, h)) return;
            anim.speed = rate;
            anim.CrossFadeInFixedTime(h, fade, 0, 0f);
        }

        void ToLocomotion(float fade)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            anim.speed = 1f;
            anim.CrossFadeInFixedTime(LocoHash, fade, 0);
        }

        void UpdateLook()
        {
            if (renderers == null) return;
            bool flash = Time.time < flashUntil;
            // Mixamo skins have no emission mask, so this tints the whole body: keep idle faint.
            Color emit = flash ? Color.white * 0.25f : glow * (0.04f + telegraph * telegraph * 0.3f);
            block.SetColor("_EmissionColor", emit);
            foreach (var r in renderers)
                if (r != null && !(r is ParticleSystemRenderer)) r.SetPropertyBlock(block);
            if (sealLight != null)
            {
                sealLight.color = telegraph > 0.01f ? Color.Lerp(glow, new Color(1f, 0.25f, 0.05f), telegraph) : glow;
                sealLight.intensity = 0.8f + telegraph * 4.5f + (IsBoss ? 1.5f : 0f);
            }
        }

        static Material ichorMat;

        static void Ichor(Vector3 pos, Vector3 dir, HitKind kind)
        {
            var go = new GameObject("Ichor");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.up);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.1f, 0.9f), new Color(0.15f, 0.9f, 1f));
            main.gravityModifier = 1.6f;
            main.duration = 0.3f;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(kind == HitKind.Light ? 12 : 26)) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 35f;
            sh.radius = 0.05f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (ichorMat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                ichorMat = new Material(shader);
                if (ichorMat.HasProperty("_BaseColor")) ichorMat.SetColor("_BaseColor", Color.white * 1.5f);
            }
            r.material = ichorMat;
            ps.Play();
            Destroy(go, 1.2f);
        }

        static void Shockwave(Vector3 pos, float radius)
        {
            var go = new GameObject("Shockwave");
            go.transform.position = pos + Vector3.up * 0.15f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 0.45f;
            main.startSpeed = radius / 0.45f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startColor = new Color(0.85f, 0.3f, 1f);
            main.duration = 0.2f;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.3f;
            sh.rotation = new Vector3(90f, 0f, 0f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (ichorMat == null) Ichor(pos, Vector3.up, HitKind.Light);
            r.material = ichorMat;
            ps.Play();
            Destroy(go, 1f);
        }

        // ------------------------------------------------------------------ HUD

        static GUIStyle bossName;

        void OnGUI()
        {
            if (!IsAlive || Camera.main == null) return;
            if (IsBoss)
            {
                if (state == State.Spawning) return;
                bossName ??= new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                float w = Mathf.Min(760f, Screen.width * 0.6f);
                // Below the objective line and its distance marker at the top centre.
                var bar = new Rect((Screen.width - w) * 0.5f, 96f, w, 12f);
                bossName.normal.textColor = new Color(1f, 0.85f, 0.95f);
                GUI.Label(new Rect(bar.x, bar.y - 30f, w, 26f), displayName + "   -   PHASE " + Phase, bossName);
                Bar(bar, HpFraction, Phase == 3 ? new Color(1f, 0.2f, 0.15f) : new Color(0.85f, 0.25f, 1f));
                Bar(new Rect(bar.x, bar.yMax + 3f, w, 4f), damageSinceStagger / staggerThreshold, new Color(1f, 0.9f, 0.3f));
                return;
            }
            if (Time.time - lastDamaged > 4f) return;
            Vector3 sp = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * (cc.height + 0.35f));
            if (sp.z <= 0f || sp.z > 30f) return;
            Bar(new Rect(sp.x - 32f, Screen.height - sp.y, 64f, 5f), HpFraction, new Color(0.85f, 0.25f, 1f));
        }

        static void Bar(Rect r, float fill, Color c)
        {
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), Texture2D.whiteTexture);
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
