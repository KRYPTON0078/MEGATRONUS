using UnityEngine;

namespace Cypher.CharacterSystem
{
    /// <summary>
    /// Applies PlayerAppearance onto named gear/skin slots only.
    /// Does not blanket-tint unknown mesh names (avoids greying Mixamo body).
    /// </summary>
    public class AppearanceApplier : MonoBehaviour
    {
        [SerializeField] PlayerAppearance appearance;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public PlayerAppearance Appearance
        {
            get
            {
                if (appearance == null)
                    appearance = PlayerAppearance.LoadOrCreateRuntime();
                return appearance;
            }
            set => appearance = value;
        }

        void Start() => Apply();

        public void Apply()
        {
            var app = Appearance;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                string n = r.name.ToLowerInvariant();
                if (n.Contains("staff") || n.Contains("trail") || n.Contains("tipglow")) continue;

                Color tint;
                float emissive = 0f;
                Color emit = Color.black;

                if (IsHair(n)) tint = app.Hair;
                else if (IsSkin(n)) tint = app.Skin;
                else if (IsShoes(n)) tint = app.Shoes;
                else if (IsPants(n)) tint = app.Pants;
                else if (IsVest(n) || IsTop(n)) tint = app.Top;
                else if (IsAccent(n))
                {
                    tint = Color.Lerp(app.Top, app.Accent, 0.35f);
                    emissive = 1.4f;
                    emit = app.Accent;
                }
                else
                {
                    // Leave Mixamo textured body alone.
                    continue;
                }

                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, tint);
                block.SetColor(ColorId, tint);
                if (emissive > 0f)
                    block.SetColor(EmissionId, emit * emissive);
                r.SetPropertyBlock(block);
            }
        }

        static bool IsHair(string n) =>
            n.Contains("hair") || n.Contains("cap") || n.Contains("hat");

        static bool IsSkin(string n) =>
            n == "head" || n.Contains("head_") || n.Contains("face") ||
            n.Contains("skin") || n.Contains("neck") ||
            n.StartsWith("arm_") || n.Contains("hand_");

        static bool IsTop(string n) =>
            n.Contains("torso") || n.Contains("jacket") || n.Contains("top_") ||
            n.Contains("shirt") || n.Contains("suit");

        static bool IsVest(string n) =>
            n.Contains("vest") || n.Contains("chestplate") || n.Contains("chest_plate") ||
            n.Contains("armor");

        static bool IsPants(string n) =>
            n.Contains("pant") || n.Contains("trouser") || n.Contains("pants_");

        static bool IsShoes(string n) =>
            n.Contains("shoe") || n.Contains("boot") || n.Contains("foot");

        static bool IsAccent(string n) =>
            n.Contains("trim") || n.Contains("gauntlet") || n.Contains("glove") ||
            n.Contains("shoulder") || n.Contains("goggle") || n.Contains("pad") ||
            n.Contains("backpack") || n.Contains("neon") || n.Contains("cyber");
    }
}
