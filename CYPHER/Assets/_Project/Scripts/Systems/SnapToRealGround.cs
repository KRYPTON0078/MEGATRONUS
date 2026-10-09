using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Puts a globe-anchored gameplay object (trigger, marker, prop) on the real
    /// Google 3D Tiles surface once the ground is calibrated, instead of trusting a
    /// guessed ellipsoid height. Re-snaps a few times while tiles refine their LOD.
    /// </summary>
    public class SnapToRealGround : MonoBehaviour
    {
        public enum Surface
        {
            /// <summary>Lowest upward-facing tile surface: the street / lawn.</summary>
            Ground,
            /// <summary>Highest tile surface: a roof when placed on a building footprint.</summary>
            Top,
        }

        public Surface surface = Surface.Ground;
        [Tooltip("Metres above the chosen surface.")]
        public float heightOffset = 1.5f;
        public int snapPasses = 4;
        public float passInterval = 2.5f;

        [Tooltip("Distant tiles stay coarse until the player approaches; snap once more inside this range.")]
        public float nearResnapDistance = 120f;

        int passesDone;
        float timer;
        bool nearSnapped;

        void Update()
        {
            if (!CampusWorldSwitch.RealCampusActive || !CesiumGroundCalibrator.GroundLocked) return;

            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = passInterval;

            if (passesDone < snapPasses)
            {
                if (TrySnap()) passesDone++;
                return;
            }

            var cam = Camera.main;
            if (cam == null) return;
            if ((cam.transform.position - transform.position).sqrMagnitude > nearResnapDistance * nearResnapDistance)
                return;

            // Give the refined tile a moment to arrive before the final snap.
            if (!nearSnapped) { nearSnapped = true; timer = 3f; return; }
            TrySnap();
            enabled = false;
        }

        bool TrySnap()
        {
            var p = transform.position;
            if (!RealGround.TrySample(p, surface == Surface.Top, out float y)) return false;
            transform.position = new Vector3(p.x, y + heightOffset, p.z);
            return true;
        }
    }
}
