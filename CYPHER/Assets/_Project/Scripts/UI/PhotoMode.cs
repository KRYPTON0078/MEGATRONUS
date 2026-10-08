using System.IO;
using UnityEngine;
using Cypher.Player;

namespace Cypher.UI
{
    /// <summary>
    /// Photo mode for the demo meeting. P toggles: game freezes, camera flies
    /// free (WASD + mouse, Shift = fast, Q/E = down/up). F12 saves a screenshot
    /// next to the project. P again resumes play.
    /// </summary>
    public class PhotoMode : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 8f;
        [SerializeField] float fastMultiplier = 3f;
        [SerializeField] float lookSpeed = 3f;

        bool active;
        float prevTimeScale = 1f;
        Camera cam;
        SimpleFollowCamera follow;
        float yaw, pitch;

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.P))
                Toggle();

            if (!active)
                return;

            // Mouse look (hold right mouse button)
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * lookSpeed;
                pitch -= Input.GetAxis("Mouse Y") * lookSpeed;
                pitch = Mathf.Clamp(pitch, -89f, 89f);
                cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? fastMultiplier : 1f);
            Vector3 move = Vector3.zero;
            if (Input.GetKey(KeyCode.W)) move += cam.transform.forward;
            if (Input.GetKey(KeyCode.S)) move -= cam.transform.forward;
            if (Input.GetKey(KeyCode.A)) move -= cam.transform.right;
            if (Input.GetKey(KeyCode.D)) move += cam.transform.right;
            if (Input.GetKey(KeyCode.E)) move += Vector3.up;
            if (Input.GetKey(KeyCode.Q)) move -= Vector3.up;
            cam.transform.position += move.normalized * speed * Time.unscaledDeltaTime;

            if (Input.GetKeyDown(KeyCode.F12))
            {
                string dir = Path.Combine(Application.dataPath, "..", "Screenshots");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, $"MEGATRONUS_{System.DateTime.Now:yyyyMMdd_HHmmss}.png");
                ScreenCapture.CaptureScreenshot(file, 2);
                Debug.Log("[MEGATRONUS] Screenshot saved: " + file);
            }
        }

        void Toggle()
        {
            cam = Camera.main;
            if (cam == null)
                return;

            active = !active;
            if (active)
            {
                prevTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                follow = cam.GetComponent<SimpleFollowCamera>();
                if (follow != null)
                    follow.enabled = false;
                var euler = cam.transform.rotation.eulerAngles;
                yaw = euler.y;
                pitch = euler.x > 180f ? euler.x - 360f : euler.x;
            }
            else
            {
                Time.timeScale = prevTimeScale;
                if (follow != null)
                    follow.enabled = true;
            }
        }

        void OnGUI()
        {
            if (!active)
                return;
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(1f, 1f, 1f, 0.8f) }
            };
            GUI.Label(new Rect(12, Screen.height - 32, Screen.width, 24),
                "PHOTO MODE  -  WASD move | RMB look | Shift fast | Q/E down/up | F12 screenshot | P exit", style);
        }
    }
}
