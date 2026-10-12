using System.Collections.Generic;
using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Physical death for any humanoid Krypton (Quaternius, MetaHuman, Mixamo): the ragdoll is built from
    /// the Animator's human bones on demand, so nothing rides on the skeleton while he is alive.
    /// </summary>
    public class KryptonRagdoll : MonoBehaviour
    {
        [SerializeField] float totalMass = 75f;
        [SerializeField] float impulse = 3.5f;

        public bool Active { get; private set; }

        readonly List<Component> added = new List<Component>();
        readonly List<Behaviour> disabled = new List<Behaviour>();

        struct Part
        {
            public HumanBodyBones bone, end;
            public float massShare, radius;
            public HumanBodyBones parent;
            public float swing, twistLow, twistHigh;
        }

        // Bone -> segment end, mass share, radius (fraction of height), ragdoll parent, joint limits.
        static readonly Part[] Parts =
        {
            new Part { bone = HumanBodyBones.Hips, end = HumanBodyBones.Spine, massShare = 0.16f, radius = 0.085f, parent = HumanBodyBones.LastBone },
            new Part { bone = HumanBodyBones.Spine, end = HumanBodyBones.Neck, massShare = 0.30f, radius = 0.095f, parent = HumanBodyBones.Hips, swing = 25f, twistLow = -20f, twistHigh = 20f },
            new Part { bone = HumanBodyBones.Head, end = HumanBodyBones.LastBone, massShare = 0.08f, radius = 0.06f, parent = HumanBodyBones.Spine, swing = 30f, twistLow = -40f, twistHigh = 40f },
            new Part { bone = HumanBodyBones.LeftUpperArm, end = HumanBodyBones.LeftLowerArm, massShare = 0.035f, radius = 0.028f, parent = HumanBodyBones.Spine, swing = 70f, twistLow = -60f, twistHigh = 60f },
            new Part { bone = HumanBodyBones.LeftLowerArm, end = HumanBodyBones.LeftHand, massShare = 0.025f, radius = 0.024f, parent = HumanBodyBones.LeftUpperArm, swing = 10f, twistLow = -90f, twistHigh = 0f },
            new Part { bone = HumanBodyBones.RightUpperArm, end = HumanBodyBones.RightLowerArm, massShare = 0.035f, radius = 0.028f, parent = HumanBodyBones.Spine, swing = 70f, twistLow = -60f, twistHigh = 60f },
            new Part { bone = HumanBodyBones.RightLowerArm, end = HumanBodyBones.RightHand, massShare = 0.025f, radius = 0.024f, parent = HumanBodyBones.RightUpperArm, swing = 10f, twistLow = -90f, twistHigh = 0f },
            new Part { bone = HumanBodyBones.LeftUpperLeg, end = HumanBodyBones.LeftLowerLeg, massShare = 0.10f, radius = 0.045f, parent = HumanBodyBones.Hips, swing = 40f, twistLow = -30f, twistHigh = 80f },
            new Part { bone = HumanBodyBones.LeftLowerLeg, end = HumanBodyBones.LeftFoot, massShare = 0.05f, radius = 0.035f, parent = HumanBodyBones.LeftUpperLeg, swing = 10f, twistLow = -100f, twistHigh = 0f },
            new Part { bone = HumanBodyBones.RightUpperLeg, end = HumanBodyBones.RightLowerLeg, massShare = 0.10f, radius = 0.045f, parent = HumanBodyBones.Hips, swing = 40f, twistLow = -30f, twistHigh = 80f },
            new Part { bone = HumanBodyBones.RightLowerLeg, end = HumanBodyBones.RightFoot, massShare = 0.05f, radius = 0.035f, parent = HumanBodyBones.RightUpperLeg, swing = 10f, twistLow = -100f, twistHigh = 0f },
        };

        /// <summary>Goes limp, inheriting the current velocity plus a push along <paramref name="hitDirection"/>.</summary>
        public bool Activate(Vector3 hitDirection)
        {
            if (Active)
                return true;
            var anim = GetComponentInChildren<Animator>();
            if (anim == null || !anim.isHuman)
                return false;

            var cc = GetComponent<CharacterController>();
            Vector3 velocity = cc != null ? cc.velocity : Vector3.zero;
            float height = cc != null ? cc.height : 1.8f;

            var bodies = new Dictionary<HumanBodyBones, Rigidbody>();
            foreach (var part in Parts)
            {
                var bone = anim.GetBoneTransform(part.bone);
                if (bone == null)
                    continue;
                var body = bone.gameObject.AddComponent<Rigidbody>();
                body.mass = totalMass * part.massShare;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                added.Add(AddCollider(anim, bone, part, height));
                bodies[part.bone] = body;

                if (bodies.TryGetValue(part.parent, out var parentBody))
                {
                    var joint = bone.gameObject.AddComponent<CharacterJoint>();
                    added.Add(joint);
                    joint.connectedBody = parentBody;
                    joint.enableProjection = true;
                    Vector3 along = SegmentDirection(anim, bone, part);
                    joint.axis = bone.InverseTransformDirection(Vector3.Cross(along, anim.transform.right).normalized);
                    joint.swingAxis = bone.InverseTransformDirection(anim.transform.right);
                    joint.lowTwistLimit = new SoftJointLimit { limit = part.twistLow };
                    joint.highTwistLimit = new SoftJointLimit { limit = part.twistHigh };
                    joint.swing1Limit = new SoftJointLimit { limit = part.swing };
                    joint.swing2Limit = new SoftJointLimit { limit = part.swing };
                }
            }
            if (bodies.Count == 0)
                return false;

            // Overlapping limb capsules would otherwise push each other apart and make the body jitter.
            var colliders = new List<Collider>();
            foreach (var body in bodies.Values)
                colliders.AddRange(body.GetComponents<Collider>());
            for (int i = 0; i < colliders.Count; i++)
                for (int j = i + 1; j < colliders.Count; j++)
                    Physics.IgnoreCollision(colliders[i], colliders[j]);

            disabled.Clear();
            foreach (var behaviour in GetComponentsInChildren<MonoBehaviour>())
            {
                if (behaviour == this || behaviour is PlayerHealth)
                    continue;
                if ((behaviour is KryptonController || behaviour is KryptonAnimatorDriver || behaviour is KryptonBodyIK
                    || behaviour is KryptonCombat) && behaviour.enabled)
                {
                    behaviour.enabled = false;
                    disabled.Add(behaviour);
                }
            }
            anim.enabled = false;
            if (cc != null)
                cc.enabled = false;

            Vector3 push = hitDirection.sqrMagnitude > 1e-4f ? hitDirection : Vector3.zero;
            if (push.sqrMagnitude > 1f) push = push.normalized * Mathf.Min(push.magnitude, 14f);
            else push *= impulse;
            foreach (var body in bodies.Values)
            {
                added.Add(body);
                body.linearVelocity = velocity;
                body.AddForce(push, ForceMode.VelocityChange);
            }
            Active = true;
            return true;
        }

        /// <summary>Back to an animated character (checkpoint respawn): strips the physics and re-enables control.</summary>
        public void Deactivate()
        {
            if (!Active)
                return;
            foreach (var c in added)
                if (c is CharacterJoint) Destroy(c);
            foreach (var c in added)
                if (c is Collider) Destroy(c);
            foreach (var c in added)
                if (c is Rigidbody) Destroy(c);
            added.Clear();
            var anim = GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                anim.enabled = true;
                anim.Rebind();
            }
            var cc = GetComponent<CharacterController>();
            if (cc != null)
                cc.enabled = true;
            foreach (var b in disabled)
                if (b != null) b.enabled = true;
            disabled.Clear();
            Active = false;
        }

        static Vector3 SegmentDirection(Animator anim, Transform bone, Part part)
        {
            var end = part.end != HumanBodyBones.LastBone ? anim.GetBoneTransform(part.end) : null;
            return end != null ? (end.position - bone.position).normalized : anim.transform.up;
        }

        static Collider AddCollider(Animator anim, Transform bone, Part part, float height)
        {
            float scale = Mathf.Max(bone.lossyScale.x, 1e-4f);
            var end = part.end != HumanBodyBones.LastBone ? anim.GetBoneTransform(part.end) : null;
            if (end == null)
            {
                var sphere = bone.gameObject.AddComponent<SphereCollider>();
                sphere.radius = part.radius * height * 1.6f / scale;
                sphere.center = bone.InverseTransformPoint(bone.position + anim.transform.up * part.radius * height);
                return sphere;
            }

            Vector3 local = bone.InverseTransformPoint(end.position);
            int axis = 0;
            if (Mathf.Abs(local.y) > Mathf.Abs(local[axis])) axis = 1;
            if (Mathf.Abs(local.z) > Mathf.Abs(local[axis])) axis = 2;
            var capsule = bone.gameObject.AddComponent<CapsuleCollider>();
            capsule.direction = axis;
            capsule.radius = part.radius * height / scale;
            capsule.height = local.magnitude + capsule.radius * 2f;
            capsule.center = local * 0.5f;
            return capsule;
        }
    }
}
