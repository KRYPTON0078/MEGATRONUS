using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Crew members unlocked by finishing chapters (Zhang Xian after Chapter 1, etc).
    /// </summary>
    public static class CrewRoster
    {
        const string PrefPrefix = "megatronus_crew_";

        public const string ZhangXian = "zhang_xian";
        public const string DanielGhost = "daniel_fragment";

        public static bool IsUnlocked(string id) =>
            !string.IsNullOrEmpty(id) && PlayerPrefs.GetInt(PrefPrefix + id, 0) == 1;

        public static void Unlock(string id, string displayName)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (PlayerPrefs.GetInt(PrefPrefix + id, 0) == 1) return;
            PlayerPrefs.SetInt(PrefPrefix + id, 1);
            PlayerPrefs.Save();
            MissionManager.Instance?.ShowBanner(
                "CREW UNLOCKED",
                displayName + " joined your crew. Check them at the Residential College.",
                5f, new Color(1f, 0.45f, 0.9f));
            Debug.Log($"[MEGATRONUS] Crew unlocked: {id}");
        }

        public static void UnlockZhangXian() => Unlock(ZhangXian, "Zhang Xian");
    }
}
