using UnityEngine;

namespace Cypher.Core
{
    /// <summary>Which chapter is being played and how far the player has unlocked (saved in PlayerPrefs).</summary>
    public static class ChapterProgress
    {
        public const int LastChapter = 2;
        const string CurrentKey = "megatronus_chapter_current";
        const string UnlockedKey = "megatronus_chapter_unlocked";

        public static int Current
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(CurrentKey, 1), 1, LastChapter);
            set
            {
                PlayerPrefs.SetInt(CurrentKey, Mathf.Clamp(value, 1, Unlocked));
                PlayerPrefs.Save();
            }
        }

        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, LastChapter);

        public static void Unlock(int chapter)
        {
            if (chapter <= Unlocked) return;
            PlayerPrefs.SetInt(UnlockedKey, Mathf.Clamp(chapter, 1, LastChapter));
            PlayerPrefs.Save();
        }
    }
}
