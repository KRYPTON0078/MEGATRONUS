using UnityEngine;
using Cypher.CharacterSystem;

namespace Cypher.Core
{
    /// <summary>
    /// Home Residential College selection (NFS Heat garage college pick).
    /// Persists to PlayerPrefs; used by hub UI and campus RC markers.
    /// </summary>
    public static class HomeCollegePrefs
    {
        public const string PrefsKey = "MEGATRONUS_HomeCollege";
        public const string DefaultCollege = "Moon Chun Memorial College";

        public static readonly string[] UndergraduateColleges =
        {
            "Chao Kuang Piu College",
            "Cheng Yu Tung College",
            "Cheong Kun Lun College",
            "Choi Kai Yau College",
            "Henry Fok Pearl Jubilee College",
            "Lui Che Woo College",
            "Ma Man Kei and Lo Pak Sam College",
            "Moon Chun Memorial College",
            "Shiu Pong College",
            "Stanley Ho East Asia College",
        };

        public const string GraduateHouse = "Graduate House";

        public static string Get()
        {
            string v = PlayerPrefs.GetString(PrefsKey, DefaultCollege);
            return string.IsNullOrEmpty(v) ? DefaultCollege : v;
        }

        public static void Set(string collegeName)
        {
            PlayerPrefs.SetString(PrefsKey, collegeName);
            PlayerPrefs.Save();
        }

        public static int IndexOf(string name)
        {
            for (int i = 0; i < UndergraduateColleges.Length; i++)
                if (UndergraduateColleges[i] == name) return i;
            return 7; // Moon Chun
        }
    }
}
