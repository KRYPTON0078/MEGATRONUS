using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Rectorate PA speaker on the day campus. Plays the curfew broadcast shortly
    /// after the scene starts and then every few minutes - conspiracy texture.
    /// </summary>
    public class CurfewBroadcast : MonoBehaviour
    {
        [SerializeField] AudioClip broadcastClip;
        [SerializeField] float firstDelay = 18f;
        [SerializeField] float repeatEvery = 150f;

        AudioSource src;
        float nextAt;

        public void SetClip(AudioClip clip) => broadcastClip = clip;

        void Start()
        {
            src = gameObject.AddComponent<AudioSource>();
            src.clip = broadcastClip;
            src.spatialBlend = 0f;      // campus-wide PA
            src.volume = 0.55f;
            src.pitch = 0.97f;          // slightly low - old speakers
            nextAt = Time.time + firstDelay;
        }

        void Update()
        {
            if (broadcastClip == null || Time.time < nextAt) return;
            nextAt = Time.time + repeatEvery;
            src.Play();
            MissionManager.Instance?.ShowBanner("RECTORATE BROADCAST",
                "\"Campus curfew begins at 22:00. The night campus is closed for... maintenance.\"",
                4f, new Color(1f, 0.65f, 0.2f));
        }
    }
}
