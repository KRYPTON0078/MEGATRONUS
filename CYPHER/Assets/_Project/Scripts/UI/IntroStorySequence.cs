using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// The 2-minute narrated lore intro. Timed beats: voiceover WAV + typewriter
    /// subtitle + slow camera dolly segment, over the night campus with titan
    /// silhouettes. Space skips a beat, Esc skips the whole intro.
    /// Ends by starting Mission 1 and loading Campus_Day.
    /// </summary>
    public class IntroStorySequence : MonoBehaviour
    {
        [SerializeField] string[] beatTexts;
        [SerializeField] AudioClip[] beatClips;
        [SerializeField] Vector3[] camFrom;
        [SerializeField] Vector3[] camTo;
        [SerializeField] Vector3[] lookAt;
        [SerializeField] float minBeatSeconds = 9f;
        [SerializeField] string nextScene = "Campus_Day";

        Camera cam;
        AudioSource voice;
        AudioSource drone;
        int beat = -1;
        float beatStart;
        float beatDuration;
        bool done;

        void Start()
        {
            cam = Camera.main;
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 0f;
            voice.volume = 1f;

            drone = gameObject.AddComponent<AudioSource>();
            drone.clip = ProceduralAudio.Drone();
            drone.loop = true;
            drone.volume = 0.32f;
            drone.spatialBlend = 0f;
            drone.Play();

            NextBeat();
        }

        void NextBeat()
        {
            beat++;
            if (beatTexts == null || beat >= beatTexts.Length)
            {
                Finish();
                return;
            }

            beatStart = Time.time;
            var clip = (beatClips != null && beat < beatClips.Length) ? beatClips[beat] : null;
            beatDuration = Mathf.Max(minBeatSeconds, clip != null ? clip.length + 1.2f : minBeatSeconds);

            if (clip != null)
            {
                voice.Stop();
                voice.clip = clip;
                voice.Play();
            }
        }

        void Update()
        {
            if (done || beat < 0 || beatTexts == null || beat >= beatTexts.Length)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Finish();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Space))
            {
                NextBeat();
                return;
            }

            float t = (Time.time - beatStart) / beatDuration;
            if (t >= 1f)
            {
                NextBeat();
                return;
            }

            // Camera dolly for this beat.
            if (cam != null && camFrom != null && beat < camFrom.Length && beat < camTo.Length)
            {
                float eased = Mathf.SmoothStep(0f, 1f, t);
                cam.transform.position = Vector3.Lerp(camFrom[beat], camTo[beat], eased);
                if (lookAt != null && beat < lookAt.Length)
                {
                    var dir = (lookAt[beat] - cam.transform.position).normalized;
                    if (dir.sqrMagnitude > 0.001f)
                        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation,
                            Quaternion.LookRotation(dir), 3.5f * Time.deltaTime);
                }
            }
        }

        void Finish()
        {
            if (done)
                return;
            done = true;

            var mm = MissionManager.EnsureExists();
            mm.BeginPartOne();

            if (Cypher.Core.GameState.Instance == null)
                new GameObject("GameState").AddComponent<Cypher.Core.GameState>();

            SceneManager.LoadScene(nextScene, LoadSceneMode.Single);
        }

        void OnGUI()
        {
            if (done || beat < 0 || beatTexts == null || beat >= beatTexts.Length)
                return;

            // Letterbox bars.
            float barH = Screen.height * 0.12f;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, barH), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - barH, Screen.width, barH), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float t = (Time.time - beatStart) / beatDuration;

            bool isTitleBeat = beat == beatTexts.Length - 1;
            if (isTitleBeat)
            {
                var title = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 84,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.2f, 1f, 1f, Mathf.Clamp01(t * 3f)) }
                };
                GUI.Label(new Rect(0, Screen.height * 0.36f, Screen.width, 120f), "MEGATRONUS", title);
            }

            // Typewriter subtitle.
            string full = beatTexts[beat];
            int chars = Mathf.Min(full.Length, Mathf.FloorToInt((Time.time - beatStart) * 42f));
            string shown = full.Substring(0, chars);

            var sub = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(0.95f, 0.97f, 1f) }
            };
            var shadow = new GUIStyle(sub) { normal = { textColor = Color.black } };

            var rect = new Rect(Screen.width * 0.5f - 460f, Screen.height - barH - 86f, 920f, 78f);
            var rectShadow = rect; rectShadow.x += 1.5f; rectShadow.y += 1.5f;
            GUI.Label(rectShadow, shown, shadow);
            GUI.Label(rect, shown, sub);

            var hint = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.LowerRight,
                normal = { textColor = new Color(1f, 1f, 1f, 0.45f) }
            };
            GUI.Label(new Rect(0, Screen.height - 28f, Screen.width - 20f, 22f),
                "SPACE next   |   ESC skip intro", hint);
        }

        public void SetBeats(string[] texts, AudioClip[] clips, Vector3[] from, Vector3[] to, Vector3[] look)
        {
            beatTexts = texts;
            beatClips = clips;
            camFrom = from;
            camTo = to;
            lookAt = look;
        }
    }
}
