using System.Collections;
using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Camera-following rain. While the Selo bleeds it falls upward (glowing Essencia);
    /// once the Warden dies it turns back into ordinary rain. Storm scales density,
    /// hiss and lightning.
    /// </summary>
    public class NightRain : MonoBehaviour
    {
        public static NightRain Instance { get; private set; }

        [SerializeField] bool upward = true;
        [SerializeField, Range(0f, 2f)] float storm = 1f;
        [SerializeField] Color essenciaTint = new Color(0.45f, 0.95f, 1f, 0.55f);
        [SerializeField] Color waterTint = new Color(0.7f, 0.82f, 1f, 0.32f);

        ParticleSystem rain, splash;
        ParticleSystemRenderer rainRenderer;
        AudioSource hiss;
        Light lightning;
        Transform cam, player;
        float groundY, nextGroundSample, nextStrike;

        void Awake()
        {
            Instance = this;
            rain = MakeSystem("Rain", 14000);
            rainRenderer = rain.GetComponent<ParticleSystemRenderer>();
            rainRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            rainRenderer.lengthScale = 1f;
            splash = MakeSystem("Splash", 3000);

            hiss = gameObject.AddComponent<AudioSource>();
            hiss.clip = NightFx.RainLoop;
            hiss.loop = true;
            hiss.spatialBlend = 0f;
            hiss.Play();

            var lgo = new GameObject("Lightning");
            lgo.transform.SetParent(transform, false);
            lgo.transform.rotation = Quaternion.Euler(62f, 30f, 0f);
            lightning = lgo.AddComponent<Light>();
            lightning.type = LightType.Directional;
            lightning.color = new Color(0.72f, 0.8f, 1f);
            lightning.intensity = 0f;
            lightning.shadows = LightShadows.None;

            nextStrike = Time.time + Random.Range(6f, 12f);
            Apply();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool Upward => upward;

        public void SetUpward(bool up)
        {
            if (upward == up) return;
            upward = up;
            Apply();
        }

        public void SetStorm(float s)
        {
            storm = Mathf.Clamp(s, 0f, 2f);
            Apply();
        }

        /// <summary>Re-apply emission rates after a GraphicsQuality change.</summary>
        public void RefreshQuality() => Apply();

        ParticleSystem MakeSystem(string name, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            main.loop = true;
            main.gravityModifier = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = NightFx.Additive(Color.white);
            return ps;
        }

        void Apply()
        {
            if (rain == null) return;
            var tint = upward ? essenciaTint : waterTint;

            var m = rain.main;
            float speed = upward ? 6.5f : 15f, height = upward ? 16f : 18f;
            // Direction comes from an explicit world-space velocity; shape direction is ignored.
            m.startSpeed = 0f;
            m.startLifetime = height / speed;
            var vel = rain.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            float dir = upward ? 1f : -1f;
            vel.x = new ParticleSystem.MinMaxCurve(upward ? -0.15f : 0.6f, upward ? 0.15f : 1.1f);
            vel.y = new ParticleSystem.MinMaxCurve(dir * speed * 0.85f, dir * speed * 1.15f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            m.startSize = new ParticleSystem.MinMaxCurve(upward ? 0.03f : 0.022f, upward ? 0.05f : 0.032f);
            m.startColor = new ParticleSystem.MinMaxGradient(tint, tint * new Color(1f, 1f, 1f, 0.5f));
            rainRenderer.velocityScale = upward ? 0.09f : 0.055f;
            rainRenderer.sharedMaterial.SetColor("_BaseColor", upward ? new Color(1.6f, 1.6f, 1.6f, 1f) : Color.white);

            var sh = rain.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(44f, 0.2f, 44f);
            sh.rotation = Vector3.zero;
            sh.position = Vector3.zero;
            sh.randomDirectionAmount = 0f;
            rain.transform.localPosition = new Vector3(0f, upward ? -0.4f : height, 0f);

            float density = storm * GraphicsQuality.RainScale;
            var em = rain.emission;
            em.rateOverTime = (upward ? 1500f : 3200f) * density;
            m.maxParticles = Mathf.Max(500, Mathf.RoundToInt(14000 * GraphicsQuality.RainScale));

            // Splash: impact rings in rain; slow seeping motes when it rises.
            var sm = splash.main;
            var ssh = splash.shape;
            ssh.shapeType = ParticleSystemShapeType.Box;
            ssh.scale = new Vector3(26f, 0.05f, 26f);
            ssh.position = Vector3.zero;
            var sr = splash.GetComponent<ParticleSystemRenderer>();
            var sol = splash.sizeOverLifetime;
            sol.enabled = true;
            var col = splash.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            ssh.rotation = Vector3.zero;
            sm.startSpeed = 0f;
            var svel = splash.velocityOverLifetime;
            svel.space = ParticleSystemSimulationSpace.World;
            svel.enabled = upward;
            if (upward)
            {
                svel.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                svel.y = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
                svel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                sm.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                sm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                sm.startColor = new Color(essenciaTint.r, essenciaTint.g, essenciaTint.b, 0.8f);
                sr.renderMode = ParticleSystemRenderMode.Billboard;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
                var e = splash.emission;
                e.rateOverTime = 260f * density;
            }
            else
            {
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
                sm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
                sm.startColor = new Color(0.8f, 0.9f, 1f, 0.35f);
                sr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.3f, 1f, 1f));
                var e = splash.emission;
                e.rateOverTime = 900f * density;
            }
            splash.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            if (!rain.isPlaying) rain.Play();
            if (!splash.isPlaying) splash.Play();

            hiss.volume = (upward ? 0.12f : 0.3f) * Mathf.Clamp01(storm);
            hiss.pitch = upward ? 0.72f : 1f;
        }

        void LateUpdate()
        {
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (player == null)
            {
                var kc = FindAnyObjectByType<Cypher.Player.KryptonController>();
                if (kc != null) player = kc.transform;
            }
            Transform anchor = player != null ? player : cam;
            if (anchor == null) return;

            if (Time.time > nextGroundSample)
            {
                nextGroundSample = Time.time + 0.5f;
                groundY = RealGround.TrySample(anchor.position, false, out float y) ? y
                    : anchor.position.y - (anchor == cam ? 1.6f : 0f);
            }

            // Lead the camera's view a little so streaks fill the frame, not the space behind.
            Vector3 c = cam != null ? cam.position + Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized * 8f : anchor.position;
            transform.position = new Vector3(c.x, groundY, c.z);

            if (storm > 0.3f && Time.time > nextStrike)
            {
                nextStrike = Time.time + Random.Range(7f, 16f) / Mathf.Max(0.5f, storm);
                StartCoroutine(Strike());
            }
        }

        IEnumerator Strike()
        {
            float peak = 0.7f + storm * 0.5f;
            float[] pattern = { 1f, 0.15f, 0.7f, 0f, 0.45f, 0.1f };
            foreach (var p in pattern)
            {
                lightning.intensity = peak * p;
                yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.09f));
            }
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                lightning.intensity = Mathf.Lerp(peak * 0.25f, 0f, t / 0.5f);
                yield return null;
            }
            lightning.intensity = 0f;

            yield return new WaitForSecondsRealtime(Random.Range(0.4f, 1.6f));
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = NightFx.Thunder;
            src.volume = 0.55f * Mathf.Clamp01(storm);
            src.pitch = Random.Range(0.8f, 1.05f);
            src.Play();
            Destroy(src, 4.5f);
        }
    }
}
