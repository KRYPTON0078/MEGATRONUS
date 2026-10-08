using UnityEngine;
using Cypher.CharacterSystem;

namespace Cypher.UI
{
    /// <summary>
    /// Cyberpunk-lite appearance creator opened from the RC Hub.
    /// Cycle skin / hair / top / pants / shoes / accent; Save persists to PlayerPrefs.
    /// </summary>
    public class AppearanceCreatorUI : MonoBehaviour
    {
        [SerializeField] bool open;
        PlayerAppearance appearance;
        AppearanceApplier previewApplier;

        public bool IsOpen => open;

        public void Toggle()
        {
            open = !open;
            if (open)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                EnsureAppearance();
                FindPreview();
                previewApplier?.Apply();
            }
        }

        public void Close() => open = false;

        void EnsureAppearance()
        {
            if (appearance == null)
                appearance = PlayerAppearance.LoadOrCreateRuntime();
        }

        void FindPreview()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            previewApplier = player.GetComponent<AppearanceApplier>();
            if (previewApplier == null)
                previewApplier = player.AddComponent<AppearanceApplier>();
            previewApplier.Appearance = appearance;
        }

        void OnGUI()
        {
            if (!open) return;
            EnsureAppearance();

            const float w = 340f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.12f;

            GUILayout.BeginArea(new Rect(x, y, w, 420));
            GUILayout.BeginVertical("box");
            GUILayout.Label("APPEARANCE — Zenitex Lite");
            GUILayout.Space(6);

            Row("Skin", "skin", appearance.skinIndex, PlayerAppearance.SkinTones.Length);
            Row("Hair", "hair", appearance.hairIndex, PlayerAppearance.HairColors.Length);
            Row("Vest / Jacket", "top", appearance.topIndex, PlayerAppearance.TopColors.Length);
            Row("Pants", "pants", appearance.pantsIndex, PlayerAppearance.PantsColors.Length);
            Row("Boots", "shoes", appearance.shoesIndex, PlayerAppearance.ShoeColors.Length);
            Row("Accent / Neon", "accent", appearance.accentIndex, PlayerAppearance.AccentColors.Length);

            GUILayout.Space(10);
            if (GUILayout.Button("Save Look", GUILayout.Height(32)))
            {
                appearance.SaveToPrefs();
                FindPreview();
                previewApplier?.Apply();
                Debug.Log("[MEGATRONUS] Appearance saved.");
            }
            if (GUILayout.Button("Close", GUILayout.Height(28)))
                open = false;

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        void Row(string label, string slot, int index, int count)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}  [{(index % count + count) % count + 1}/{count}]", GUILayout.Width(160));
            if (GUILayout.Button("<", GUILayout.Width(36)))
            {
                appearance.Cycle(slot, -1);
                FindPreview();
                previewApplier?.Apply();
            }
            if (GUILayout.Button(">", GUILayout.Width(36)))
            {
                appearance.Cycle(slot, 1);
                FindPreview();
                previewApplier?.Apply();
            }
            GUILayout.EndHorizontal();
        }
    }
}
