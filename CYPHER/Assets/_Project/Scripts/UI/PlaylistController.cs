using UnityEngine;

namespace Cypher.UI
{
    /// <summary>
    /// RC / bike playlist stub â€” 2â€“3 AudioClips. Press 1/2/3 to switch.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class PlaylistController : MonoBehaviour
    {
        [SerializeField] AudioClip[] tracks;
        [SerializeField] int currentIndex;

        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
        }

        void Update()
        {
            if (tracks == null || tracks.Length == 0)
                return;

            if (Input.GetKeyDown(KeyCode.Alpha1)) PlayIndex(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) PlayIndex(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) PlayIndex(2);
        }

        public void PlayIndex(int index)
        {
            if (tracks == null || index < 0 || index >= tracks.Length || tracks[index] == null)
                return;

            currentIndex = index;
            source.clip = tracks[index];
            source.Play();
            Debug.Log($"[MEGATRONUS] Playlist track {index + 1}/{tracks.Length}");
        }
    }
}
