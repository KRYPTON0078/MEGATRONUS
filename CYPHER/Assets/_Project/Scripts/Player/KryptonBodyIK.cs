using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Humanoid IK on Krypton's model (needs the base layer IK pass):
    ///  - feet planted on the real ground (stairs, kerbs, slopes) with the pelvis dropped to reach,
    ///  - head / eyes track the nearest enemy or NPC in front, otherwise where the camera looks,
    ///  - the body banks into turns and pitches with acceleration (GTA-style weight).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class KryptonBodyIK : MonoBehaviour
    {
        [Header("Feet")]
        [SerializeField] float rayAbove = 0.5f;
        [SerializeField] float rayBelow = 0.6f;
        [SerializeField] float maxPelvisDrop = 0.4f;
        [SerializeField] float pelvisSmoothing = 12f;
        [SerializeField] LayerMask groundMask = ~0;

        [Header("Look")]
        [SerializeField] float lookRadius = 10f;
        [SerializeField] float lookCone = 110f;
        [SerializeField] float lookSmoothing = 5f;

        [Header("Lean")]
        [SerializeField] float maxBank = 11f;
        [SerializeField] float bankPerTurn = 0.004f;
        [SerializeField] float maxPitch = 6f;
        [SerializeField] float pitchPerAccel = 0.8f;
        [SerializeField] float leanSmoothing = 6f;

        Animator anim;
        Transform root;
        KryptonController controller;
        float pelvisOffset;
        float footWeight;
        Vector3 lookPoint;
        float lookWeight;
        Transform lookTarget;
        float nextTargetScan;
        float lastYaw;
        float lastSpeed;
        float bank;
        float pitch;
        Quaternion baseLocalRotation;
        readonly RaycastHit[] hits = new RaycastHit[8];
        readonly Collider[] nearby = new Collider[32];

        void Awake()
        {
            anim = GetComponent<Animator>();
            controller = GetComponentInParent<KryptonController>();
            root = controller != null ? controller.transform : transform.parent != null ? transform.parent : transform;
            baseLocalRotation = transform.localRotation;
            lastYaw = root.eulerAngles.y;
            lookPoint = anim.isHuman ? HeadPosition() + root.forward * 5f : transform.position;
        }

        Vector3 HeadPosition()
        {
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            return head != null ? head.position : root.position + Vector3.up * 1.65f;
        }

        float PlanarSpeed => controller != null ? controller.CurrentPlanarSpeed : 0f;
        bool Grounded => controller == null || controller.IsGrounded;

        void Update()
        {
            if (!anim.isHuman)
                return;
            UpdateLookTarget();
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float yaw = root.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastYaw = yaw;
            float speed = PlanarSpeed;
            float accel = (speed - lastSpeed) / dt;
            lastSpeed = speed;

            float targetBank = Grounded ? Mathf.Clamp(-yawRate * speed * bankPerTurn, -maxBank, maxBank) : 0f;
            float targetPitch = Grounded ? Mathf.Clamp(accel * pitchPerAccel, -maxPitch, maxPitch) : 0f;
            float k = 1f - Mathf.Exp(-leanSmoothing * dt);
            bank = Mathf.Lerp(bank, targetBank, k);
            pitch = Mathf.Lerp(pitch, targetPitch, k);
            transform.localRotation = baseLocalRotation * Quaternion.Euler(pitch, 0f, bank);
        }

        void UpdateLookTarget()
        {
            if (Time.time >= nextTargetScan)
            {
                nextTargetScan = Time.time + 0.25f;
                lookTarget = null;
                float best = float.MaxValue;
                Vector3 head = HeadPosition();
                int n = Physics.OverlapSphereNonAlloc(head, lookRadius, nearby, ~0, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    var c = nearby[i];
                    if (c.transform.IsChildOf(root))
                        continue;
                    var target = c.GetComponentInParent<IDamageable>() as Component;
                    if (target == null || target.transform.IsChildOf(root))
                        continue;
                    Vector3 to = c.bounds.center - head;
                    if (Vector3.Angle(root.forward, new Vector3(to.x, 0f, to.z)) > lookCone * 0.5f)
                        continue;
                    if (to.sqrMagnitude < best)
                    {
                        best = to.sqrMagnitude;
                        lookTarget = c.transform;
                    }
                }
            }

            Vector3 desired;
            float weight;
            if (lookTarget != null)
            {
                var col = lookTarget.GetComponent<Collider>();
                desired = col != null ? new Vector3(col.bounds.center.x, col.bounds.max.y - 0.15f, col.bounds.center.z)
                                      : lookTarget.position + Vector3.up * 1.6f;
                weight = 1f;
            }
            else
            {
                var cam = Camera.main;
                Vector3 dir = cam != null ? cam.transform.forward : root.forward;
                dir.y = Mathf.Clamp(dir.y, -0.3f, 0.3f);
                bool inFront = Vector3.Angle(root.forward, new Vector3(dir.x, 0f, dir.z)) < 100f;
                desired = HeadPosition() + (inFront ? dir : root.forward) * 8f;
                weight = inFront ? 0.6f : 0.3f;
            }
            float k = 1f - Mathf.Exp(-lookSmoothing * Time.deltaTime);
            lookPoint = Vector3.Lerp(lookPoint, desired, k);
            lookWeight = Mathf.Lerp(lookWeight, weight, k);
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || !anim.isHuman)
                return;

            anim.SetLookAtWeight(lookWeight, 0.15f, 0.75f, 1f, 0.55f);
            anim.SetLookAtPosition(lookPoint);

            float speed = PlanarSpeed;
            float targetWeight = Grounded ? Mathf.Lerp(1f, 0.15f, Mathf.Clamp01(speed / 3f)) : 0f;
            footWeight = Mathf.MoveTowards(footWeight, targetWeight, Time.deltaTime * 4f);

            bool hitL = ProbeFoot(AvatarIKGoal.LeftFoot, out Vector3 posL, out Quaternion rotL, out float offL);
            bool hitR = ProbeFoot(AvatarIKGoal.RightFoot, out Vector3 posR, out Quaternion rotR, out float offR);

            float drop = 0f;
            if (hitL || hitR)
                drop = Mathf.Clamp(Mathf.Min(hitL ? offL : 0f, hitR ? offR : 0f), -maxPelvisDrop, 0f);
            pelvisOffset = Mathf.Lerp(pelvisOffset, drop * footWeight, 1f - Mathf.Exp(-pelvisSmoothing * Time.deltaTime));
            anim.bodyPosition += Vector3.up * pelvisOffset;

            ApplyFoot(AvatarIKGoal.LeftFoot, hitL, posL, rotL);
            ApplyFoot(AvatarIKGoal.RightFoot, hitR, posR, rotR);
        }

        bool ProbeFoot(AvatarIKGoal goal, out Vector3 position, out Quaternion rotation, out float offset)
        {
            Vector3 foot = anim.GetIKPosition(goal);
            rotation = anim.GetIKRotation(goal);
            position = foot;
            offset = 0f;

            // Ankle height above the root plane as animated; keep it above whatever ground is hit.
            float ankle = Mathf.Max(0f, Vector3.Dot(foot - root.position, Vector3.up));
            Vector3 origin = new Vector3(foot.x, root.position.y + rayAbove, foot.z);
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, hits, rayAbove + rayBelow, groundMask,
                QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            RaycastHit ground = default;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(root) || hits[i].distance >= nearest)
                    continue;
                nearest = hits[i].distance;
                ground = hits[i];
            }
            if (nearest == float.MaxValue || Vector3.Angle(ground.normal, Vector3.up) > 50f)
                return false;

            position = ground.point + Vector3.up * ankle;
            offset = position.y - foot.y;
            rotation = Quaternion.FromToRotation(Vector3.up, ground.normal) * rotation;
            return true;
        }

        void ApplyFoot(AvatarIKGoal goal, bool hit, Vector3 position, Quaternion rotation)
        {
            float w = hit ? footWeight : 0f;
            anim.SetIKPositionWeight(goal, w);
            anim.SetIKRotationWeight(goal, w * 0.8f);
            if (hit)
            {
                anim.SetIKPosition(goal, position);
                anim.SetIKRotation(goal, rotation);
            }
        }
    }
}
