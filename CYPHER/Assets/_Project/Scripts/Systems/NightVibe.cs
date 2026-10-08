using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// The weird UM night vibe: heartbeat fog pulse, low ambient drone, and
    /// distant procedural monster roars.
    /// </summary>
    public class NightVibe : MonoBehaviour
    {
        [SerializeField] float fogPulseAmp = 0.007f;
        [SerializeField] float fogPulseSpeed = 0.9f;
        [SerializeField] Vector2 roarIntervalRange = new Vector2(9f, 17f);

        float baseFogDensity;
        AudioSource drone;
        float nextRoar;

        void Start()
        {
            baseFogDensity = RenderSettings.fogDensity;

            drone = gameObject.AddComponent<AudioSource>();
            drone.clip = ProceduralAudio.Drone();
            drone.loop = true;
            drone.volume = 0.22f;
            drone.spatialBlend = 0f;
            drone.Play();

            ScheduleRoar();
        }

        void Update()
        {
            // Heartbeat-like double pulse.
            float t = Time.time * fogPulseSpeed;
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f)), 6f)
                       + 0.6f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin((t - 0.13f) * Mathf.PI * 2f)), 6f);
            RenderSettings.fogDensity = baseFogDensity + fogPulseAmp * beat;

            if (Time.time >= nextRoar)
            {
                ScheduleRoar();
                var cam = Camera.main;
                Vector3 pos = (cam != null ? cam.transform.position : Vector3.zero)
                              + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(25f, 45f);
                AudioSource.PlayClipAtPoint(ProceduralAudio.Roar(), pos, 0.8f);
            }
        }

        void ScheduleRoar()
        {
            nextRoar = Time.time + Random.Range(roarIntervalRange.x, roarIntervalRange.y);
        }
    }
}
