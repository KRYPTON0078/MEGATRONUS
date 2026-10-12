using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cypher.Core;
using Cypher.Player;
using Cypher.Story;

namespace Cypher.Systems
{
    /// <summary>
    /// Cinematic nightfall after the quiz: the sun drops in a time-lapse while the camera cranes up toward the
    /// sunset, a "22:00 CURFEW" card lands, then it fades to black and loads Campus_Night.
    /// </summary>
    public class DuskTransition : MonoBehaviour
    {
        const float SunsetSeconds = 9f;
        const string NightScene = "Campus_Night";

        static DuskTransition active;

        float fade;
        float card;
        float bars;

        public static void Begin()
        {
            if (active != null)
                return;
            var go = new GameObject("DuskTransition");
            DontDestroyOnLoad(go);
            active = go.AddComponent<DuskTransition>();
            active.StartCoroutine(active.Run());
        }

        IEnumerator Run()
        {
            var player = FindAnyObjectByType<KryptonController>();
            if (player != null)
            {
                player.enabled = false;
                var anim = player.GetComponentInChildren<Animator>();
                if (anim != null) anim.SetFloat("Speed", 0f);
            }
            var cam = Camera.main;
            var follow = cam != null ? cam.GetComponent<SimpleFollowCamera>() : null;
            if (follow != null) follow.enabled = false;

            var sun = RenderSettings.sun;
            Quaternion sunFrom = sun != null ? sun.transform.rotation : Quaternion.identity;
            float sunIntensity = sun != null ? sun.intensity : 1f;
            Color sunColor = sun != null ? sun.color : Color.white;
            // Set low in the west-north-west so the sunset sits behind the campus axis.
            Quaternion sunTo = Quaternion.Euler(-6f, 115f, 0f);

            Material sky = RenderSettings.skybox != null ? new Material(RenderSettings.skybox) : null;
            if (sky != null) RenderSettings.skybox = sky;
            float skyExposure = sky != null && sky.HasProperty("_Exposure") ? sky.GetFloat("_Exposure") : 1f;
            float ambient = RenderSettings.ambientIntensity;
            Color fogFrom = RenderSettings.fogColor;

            Vector3 camFrom = cam != null ? cam.transform.position : Vector3.zero;
            Quaternion camRotFrom = cam != null ? cam.transform.rotation : Quaternion.identity;
            Vector3 pivot = player != null ? player.transform.position : camFrom;

            DialogueDirector.Say("dusk_01");

            float t0 = Time.unscaledTime;
            while (true)
            {
                float t = (Time.unscaledTime - t0) / SunsetSeconds;
                if (t >= 1f) break;
                float e = Mathf.SmoothStep(0f, 1f, t);
                bars = Mathf.Clamp01(t * 4f);

                if (sun != null)
                {
                    sun.transform.rotation = Quaternion.Slerp(sunFrom, sunTo, e);
                    sun.intensity = Mathf.Lerp(sunIntensity, 0.04f, e * e);
                    var golden = new Color(1f, 0.52f, 0.22f);
                    var dusk = new Color(0.55f, 0.32f, 0.75f);
                    sun.color = e < 0.6f ? Color.Lerp(sunColor, golden, e / 0.6f) : Color.Lerp(golden, dusk, (e - 0.6f) / 0.4f);
                }
                if (sky != null && sky.HasProperty("_Exposure"))
                    sky.SetFloat("_Exposure", Mathf.Lerp(skyExposure, 0.12f, e));
                RenderSettings.ambientIntensity = Mathf.Lerp(ambient, 0.25f, e);
                RenderSettings.fogColor = Color.Lerp(fogFrom, new Color(0.08f, 0.06f, 0.16f), e);

                if (cam != null)
                {
                    // Crane up and swing to face the sunset.
                    Vector3 west = sunTo * Vector3.back;
                    west.y = 0f;
                    west.Normalize();
                    Vector3 camTo = pivot - west * 9f + Vector3.up * 7.5f;
                    cam.transform.position = Vector3.Lerp(camFrom, camTo, e);
                    var lookTarget = pivot + west * 60f + Vector3.up * (18f - 14f * e);
                    cam.transform.rotation = Quaternion.Slerp(camRotFrom,
                        Quaternion.LookRotation(lookTarget - cam.transform.position), e);
                }

                card = Mathf.Clamp01((t - 0.55f) * 4f);
                fade = Mathf.Clamp01((t - 0.85f) / 0.15f);
                yield return null;
            }

            fade = 1f;
            yield return new WaitForSecondsRealtime(0.4f);

            if (GameState.Instance == null)
                new GameObject("GameState").AddComponent<GameState>();
            GameState.Instance.SetPeriod(PlayPeriod.Night);
            var load = SceneManager.LoadSceneAsync(NightScene, LoadSceneMode.Single);
            while (!load.isDone)
                yield return null;

            // Hold black while the night tiles stream in, then reveal.
            yield return new WaitForSecondsRealtime(2.5f);
            card = 0f;
            float r0 = Time.unscaledTime;
            while (Time.unscaledTime - r0 < 1.5f)
            {
                float k = (Time.unscaledTime - r0) / 1.5f;
                fade = 1f - k;
                bars = 1f - k;
                yield return null;
            }
            active = null;
            Destroy(gameObject);
        }

        GUIStyle cardStyle, cardSub;

        void OnGUI()
        {
            GUI.depth = -100;
            if (bars > 0f)
            {
                float h = Screen.height * 0.11f * bars;
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, h), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0, Screen.height - h, Screen.width, h), Texture2D.whiteTexture);
            }
            if (fade > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, fade);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            }
            if (card > 0f)
            {
                cardStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 72, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                cardSub ??= new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
                cardStyle.normal.textColor = new Color(1f, 0.3f, 0.75f, card);
                cardSub.normal.textColor = new Color(0.85f, 0.95f, 1f, card * 0.9f);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, Screen.height * 0.36f, Screen.width, 90f), "22:00", cardStyle);
                GUI.Label(new Rect(0, Screen.height * 0.36f + 84f, Screen.width, 30f), "C U R F E W", cardSub);
            }
            GUI.color = Color.white;
        }
    }
}
