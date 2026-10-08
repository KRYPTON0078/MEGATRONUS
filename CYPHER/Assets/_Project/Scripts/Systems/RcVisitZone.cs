using UnityEngine;
using Cypher.Core;

namespace Cypher.Systems
{
    /// <summary>
    /// Walk into an RC marker to set it as home college (NFS Heat garage pick).
    /// </summary>
    public class RcVisitZone : MonoBehaviour
    {
        public string collegeName;
        public bool isHome;

        float cooldown;

        void OnTriggerEnter(Collider other)
        {
            if (cooldown > 0f) return;
            if (other == null || !other.CompareTag("Player")) return;
            if (string.IsNullOrEmpty(collegeName)) return;

            HomeCollegePrefs.Set(collegeName);
            isHome = true;
            cooldown = 2f;

            var mm = MissionManager.Instance;
            mm?.ShowBanner("HOME COLLEGE", collegeName, 2.5f, new Color(0.3f, 1f, 0.9f));
            Debug.Log("[MEGATRONUS] Home college set: " + collegeName);
        }

        void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
        }
    }
}
