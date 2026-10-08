using UnityEngine;
using Cypher.Systems;

namespace Cypher.UI
{
    /// <summary>
    /// Top-center objective text, world-space objective marker, and the big
    /// mission banner (MISSION COMPLETED / ZHANG XIAN UNLOCKED / etc).
    /// </summary>
    public class ObjectiveHud : MonoBehaviour
    {
        GUIStyle objectiveStyle;
        GUIStyle bannerStyle;
        GUIStyle bannerSubStyle;
        GUIStyle markerStyle;

        void EnsureStyles()
        {
            if (objectiveStyle != null)
                return;

            objectiveStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.85f, 0.95f, 1f) }
            };
            bannerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 44,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            bannerSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = new Color(1f, 1f, 1f, 0.9f) }
            };
            markerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.3f, 1f, 1f) }
            };
        }

        void OnGUI()
        {
            var mm = MissionManager.Instance;
            if (mm == null)
                return;

            EnsureStyles();

            // Objective line (top-center).
            string obj = mm.ObjectiveText;
            if (!string.IsNullOrEmpty(obj))
            {
                var rect = new Rect(Screen.width * 0.5f - 320f, 14f, 640f, 26f);
                var shadow = rect; shadow.x += 1f; shadow.y += 1f;
                var prev = objectiveStyle.normal.textColor;
                objectiveStyle.normal.textColor = Color.black;
                GUI.Label(shadow, obj, objectiveStyle);
                objectiveStyle.normal.textColor = prev;
                GUI.Label(rect, obj, objectiveStyle);
            }

            // World marker for the current target.
            if (mm.HasTarget && Camera.main != null)
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(mm.TargetPos + Vector3.up * 3f);
                if (sp.z > 0f)
                {
                    float x = Mathf.Clamp(sp.x, 40f, Screen.width - 40f);
                    float y = Mathf.Clamp(Screen.height - sp.y, 50f, Screen.height - 60f);
                    float bob = Mathf.Sin(Time.unscaledTime * 4f) * 5f;
                    GUI.Label(new Rect(x - 20f, y - 34f + bob, 40f, 32f), "\u25BC", markerStyle);

                    var k = FindAnyObjectByType<Cypher.Player.KryptonController>();
                    if (k != null)
                    {
                        float dist = Vector3.Distance(k.transform.position, mm.TargetPos);
                        GUI.Label(new Rect(x - 50f, y - 6f + bob, 100f, 20f), $"{dist:0}m", objectiveStyle);
                    }
                }
            }

            // Banner.
            if (Time.unscaledTime < mm.BannerUntil && !string.IsNullOrEmpty(mm.BannerText))
            {
                float remain = mm.BannerUntil - Time.unscaledTime;
                float alpha = Mathf.Clamp01(remain / 0.6f);
                var c = mm.BannerColor; c.a = alpha;
                bannerStyle.normal.textColor = c;

                // Dim strip behind the banner.
                var old = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.55f * alpha);
                GUI.DrawTexture(new Rect(0, Screen.height * 0.32f, Screen.width, 140f), Texture2D.whiteTexture);
                GUI.color = old;

                GUI.Label(new Rect(0, Screen.height * 0.33f, Screen.width, 60f), mm.BannerText, bannerStyle);
                if (!string.IsNullOrEmpty(mm.BannerSub))
                {
                    var subC = bannerSubStyle.normal.textColor; subC.a = alpha;
                    bannerSubStyle.normal.textColor = subC;
                    GUI.Label(new Rect(Screen.width * 0.5f - 350f, Screen.height * 0.33f + 64f, 700f, 60f), mm.BannerSub, bannerSubStyle);
                }
            }
        }
    }
}
