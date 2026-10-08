using UnityEngine;

namespace Cypher.CharacterSystem
{
    /// <summary>
    /// Cyberpunk-lite appearance presets (skin / hair / top / pants / shoes / accent).
    /// Saved via PlayerPrefs; applied through MaterialPropertyBlocks on named renderers.
    /// </summary>
    [CreateAssetMenu(menuName = "MEGATRONUS/Player Appearance", fileName = "PlayerAppearance")]
    public class PlayerAppearance : ScriptableObject
    {
        public const string PrefsKey = "MEGATRONUS_Appearance_v1";

        [Header("Indices into preset arrays")]
        public int skinIndex;
        public int hairIndex;
        public int topIndex;
        public int pantsIndex;
        public int shoesIndex;
        public int accentIndex;

        public static readonly Color[] SkinTones =
        {
            new Color(0.96f, 0.80f, 0.68f),
            new Color(0.85f, 0.65f, 0.48f),
            new Color(0.62f, 0.42f, 0.28f),
            new Color(0.38f, 0.24f, 0.16f),
            new Color(0.92f, 0.88f, 0.82f),
        };

        public static readonly Color[] HairColors =
        {
            new Color(0.08f, 0.07f, 0.07f),
            new Color(0.35f, 0.18f, 0.08f),
            new Color(0.55f, 0.45f, 0.25f),
            new Color(0.75f, 0.15f, 0.55f),
            new Color(0.15f, 0.85f, 0.95f),
            new Color(0.95f, 0.95f, 0.98f),
        };

        public static readonly Color[] TopColors =
        {
            new Color(0.22f, 0.26f, 0.18f), // olive
            new Color(0.12f, 0.13f, 0.14f), // black ops
            new Color(0.35f, 0.30f, 0.22f), // desert
            new Color(0.18f, 0.22f, 0.28f), // slate
            new Color(0.28f, 0.12f, 0.12f), // crimson ops
        };

        public static readonly Color[] PantsColors =
        {
            new Color(0.14f, 0.15f, 0.14f),
            new Color(0.20f, 0.22f, 0.16f),
            new Color(0.10f, 0.11f, 0.12f),
            new Color(0.25f, 0.22f, 0.16f),
        };

        public static readonly Color[] ShoeColors =
        {
            new Color(0.08f, 0.08f, 0.08f),
            new Color(0.18f, 0.16f, 0.12f),
            new Color(0.12f, 0.14f, 0.12f),
            new Color(0.05f, 0.05f, 0.06f),
        };

        public static readonly Color[] AccentColors =
        {
            new Color(0.25f, 0.95f, 1f),
            new Color(1f, 0.2f, 0.65f),
            new Color(0.95f, 0.85f, 0.2f),
            new Color(0.4f, 1f, 0.45f),
            new Color(1f, 0.45f, 0.15f),
        };

        public Color Skin => SkinTones[Mod(skinIndex, SkinTones.Length)];
        public Color Hair => HairColors[Mod(hairIndex, HairColors.Length)];
        public Color Top => TopColors[Mod(topIndex, TopColors.Length)];
        public Color Pants => PantsColors[Mod(pantsIndex, PantsColors.Length)];
        public Color Shoes => ShoeColors[Mod(shoesIndex, ShoeColors.Length)];
        public Color Accent => AccentColors[Mod(accentIndex, AccentColors.Length)];

        static int Mod(int i, int n) => ((i % n) + n) % n;

        public void Cycle(string slot, int delta)
        {
            switch (slot)
            {
                case "skin": skinIndex += delta; break;
                case "hair": hairIndex += delta; break;
                case "top": topIndex += delta; break;
                case "pants": pantsIndex += delta; break;
                case "shoes": shoesIndex += delta; break;
                case "accent": accentIndex += delta; break;
            }
        }

        public void SaveToPrefs()
        {
            PlayerPrefs.SetInt(PrefsKey + "_skin", skinIndex);
            PlayerPrefs.SetInt(PrefsKey + "_hair", hairIndex);
            PlayerPrefs.SetInt(PrefsKey + "_top", topIndex);
            PlayerPrefs.SetInt(PrefsKey + "_pants", pantsIndex);
            PlayerPrefs.SetInt(PrefsKey + "_shoes", shoesIndex);
            PlayerPrefs.SetInt(PrefsKey + "_accent", accentIndex);
            PlayerPrefs.Save();
        }

        public void LoadFromPrefs()
        {
            skinIndex = PlayerPrefs.GetInt(PrefsKey + "_skin", 1);
            hairIndex = PlayerPrefs.GetInt(PrefsKey + "_hair", 0);
            topIndex = PlayerPrefs.GetInt(PrefsKey + "_top", 0);
            pantsIndex = PlayerPrefs.GetInt(PrefsKey + "_pants", 0);
            shoesIndex = PlayerPrefs.GetInt(PrefsKey + "_shoes", 0);
            accentIndex = PlayerPrefs.GetInt(PrefsKey + "_accent", 0);
        }

        public static PlayerAppearance LoadOrCreateRuntime()
        {
            var so = ScriptableObject.CreateInstance<PlayerAppearance>();
            so.LoadFromPrefs();
            return so;
        }
    }
}
