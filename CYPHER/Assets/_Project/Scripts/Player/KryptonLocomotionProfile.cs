using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Ground speeds (m/s) Krypton's locomotion clips were authored for, measured by the builder from
    /// the planted foot. They are the blend-tree thresholds, so the Animator "Speed" parameter is in m/s.
    /// </summary>
    public class KryptonLocomotionProfile : MonoBehaviour
    {
        public float walkClipSpeed = 1.4f;
        public float runClipSpeed = 3.8f;
        [Tooltip("Equal to runClipSpeed when there is no dedicated sprint clip.")]
        public float sprintClipSpeed = 3.8f;
        [Tooltip("Locomotion play-rate ceiling when moving faster than the fastest clip.")]
        public float maxOverspeedRate = 2f;
    }
}
