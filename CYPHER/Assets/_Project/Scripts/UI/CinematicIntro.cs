using UnityEngine;
using Cypher.Player;

namespace Cypher.UI
{
    /// <summary>
    /// 20-second cinematic dolly over the campus on Play (demo-meeting opener).
    /// Flies through serialized waypoints with smooth easing, ends on the player,
    /// then hands control back to SimpleFollowCamera. Any key skips.
    /// Plays once per app run.
    /// </summary>
    public class CinematicIntro : MonoBehaviour
    {
        [SerializeField] Vector3[] waypoints;
        [SerializeField] Vector3[] lookTargets;
        [SerializeField] float duration = 20f;

        static bool playedThisSession;

        Camera cam;
        SimpleFollowCamera follow;
        float t;
        bool playing;

        void Start()
        {
            // Skip the hub flythrough when arriving mid-mission (story intro owns the opening).
            var mm = Cypher.Systems.MissionManager.Instance;
            bool midMission = mm != null && mm.Step != Cypher.Systems.Ch1Step.None
                              && mm.Step != Cypher.Systems.Ch1Step.PartOneComplete;

            if (playedThisSession || midMission || waypoints == null || waypoints.Length < 2)
            {
                enabled = false;
                return;
            }

            cam = Camera.main;
            if (cam == null)
            {
                enabled = false;
                return;
            }

            follow = cam.GetComponent<SimpleFollowCamera>();
            if (follow != null)
                follow.enabled = false;

            playing = true;
            playedThisSession = true;
        }

        void LateUpdate()
        {
            if (!playing)
                return;

            if (Input.anyKeyDown)
            {
                Finish();
                return;
            }

            t += Time.deltaTime / Mathf.Max(1f, duration);
            if (t >= 1f)
            {
                Finish();
                return;
            }

            float eased = Mathf.SmoothStep(0f, 1f, t);
            cam.transform.position = SamplePath(waypoints, eased);

            Vector3 look = lookTargets != null && lookTargets.Length >= 2
                ? SamplePath(lookTargets, eased)
                : cam.transform.position + Vector3.forward;
            cam.transform.rotation = Quaternion.Slerp(
                cam.transform.rotation,
                Quaternion.LookRotation((look - cam.transform.position).normalized),
                12f * Time.deltaTime);
        }

        static Vector3 SamplePath(Vector3[] pts, float u)
        {
            if (pts.Length == 1)
                return pts[0];

            float f = u * (pts.Length - 1);
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, pts.Length - 2);
            float local = f - i;

            // Catmull-Rom for smooth motion through the waypoints.
            Vector3 p0 = pts[Mathf.Max(i - 1, 0)];
            Vector3 p1 = pts[i];
            Vector3 p2 = pts[i + 1];
            Vector3 p3 = pts[Mathf.Min(i + 2, pts.Length - 1)];
            float t2 = local * local;
            float t3 = t2 * local;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * local
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        void Finish()
        {
            playing = false;
            if (follow != null)
                follow.enabled = true;
            enabled = false;
        }

        void OnGUI()
        {
            if (!playing)
                return;
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.LowerRight,
                normal = { textColor = new Color(1f, 1f, 1f, 0.6f) }
            };
            GUI.Label(new Rect(0, Screen.height - 40, Screen.width - 24, 30), "MEGATRONUS  |  press any key to skip", style);
        }

        public void SetPath(Vector3[] points, Vector3[] looks, float seconds)
        {
            waypoints = points;
            lookTargets = looks;
            duration = seconds;
        }
    }
}
