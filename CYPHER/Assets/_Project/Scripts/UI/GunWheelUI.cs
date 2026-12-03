using UnityEngine;
using Cypher.InputSys;
using Cypher.Player;
using Cypher.Systems;
using Cypher.Weapons;

namespace Cypher.UI
{
    /// <summary>GTA-style weapon wheel on [G] — free starters + paid tiers with Essência.</summary>
    public class GunWheelUI : MonoBehaviour
    {
        bool open;
        GUIStyle title, row, price, hint;
        Texture2D white;

        void Awake() => white = Texture2D.whiteTexture;

        void Update()
        {
            if (GameInput.WeaponWheelDown) open = !open;
            if (open && GameInput.CancelDown) open = false;
        }

        void OnGUI()
        {
            // Always show equipped chip.
            var loadout = FindLoadout();
            EnsureStyles();
            if (loadout != null)
            {
                var eq = loadout.Equipped;
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(new Rect(18f, 18f, 210f, 36f), white);
                GUI.color = eq.tint;
                GUI.Label(new Rect(24f, 22f, 200f, 28f), $"[{(loadout.HasGunOut ? "GUN" : "MELEE")}] {eq.name}", title);
                GUI.color = Color.white;
            }

            if (!open) return;

            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
            GUI.color = Color.white;

            float w = 420f, h = 52f + GunCatalog.All.Length * 54f;
            var area = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);
            GUI.Box(area, "");
            GUILayout.BeginArea(new Rect(area.x + 12f, area.y + 10f, area.width - 24f, area.height - 16f));
            GUILayout.Label("WEAPON WHEEL  [G]", title);
            int banked = EssenceWallet.Instance != null ? EssenceWallet.Instance.Banked : 0;
            GUILayout.Label($"Banked Essência: {banked}", hint);
            GUILayout.Space(6);

            if (loadout == null)
            {
                GUILayout.Label("No player loadout.", row);
                GUILayout.EndArea();
                return;
            }

            for (int i = 0; i < GunCatalog.All.Length; i++)
            {
                var g = GunCatalog.All[i];
                bool owned = loadout.Owns(g.id);
                bool eq = loadout.EquippedIndex == i;
                string tag = g.price <= 0 ? "FREE" : (owned ? "OWNED" : $"{g.price} Essência");
                string label = $"{(eq ? "▶ " : "  ")}{g.name}  ·  {g.blurb}";
                var prev = GUI.backgroundColor;
                GUI.backgroundColor = eq ? g.tint : (owned ? new Color(0.25f, 0.35f, 0.4f) : new Color(0.15f, 0.15f, 0.18f));
                if (GUILayout.Button(label + $"\n{tag}  |  dmg {g.damage:0}  rng {g.range:0}m", GUILayout.Height(48)))
                {
                    if (owned) loadout.Equip(i);
                    else loadout.TryBuy(i);
                }
                GUI.backgroundColor = prev;
            }
            GUILayout.Space(4);
            GUILayout.Label("LMB / X fires when a gun is equipped. Fists = melee.", hint);
            GUILayout.EndArea();
        }

        GunLoadout FindLoadout()
        {
            var k = FindAnyObjectByType<KryptonController>();
            if (k == null) return null;
            return GunLoadout.EnsureOn(k.gameObject);
        }

        void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.55f, 1f, 1f) } };
            row = new GUIStyle(GUI.skin.button) { fontSize = 13, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            price = row;
            hint = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.75f, 0.85f, 0.9f) } };
        }
    }
}
