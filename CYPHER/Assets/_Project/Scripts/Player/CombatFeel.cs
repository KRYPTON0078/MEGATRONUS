using System.Collections;
using UnityEngine;
using Cypher.Combat;

namespace Cypher.Player
{
    /// <summary>
    /// Combat juice on Krypton: hit-stop and slow motion (one owner of Time.timeScale, so they never
    /// fight each other or the quiz freeze), camera shake and FOV punch, spark bursts, an impact flash
    /// light and impact sounds scaled by hit weight. Effects are generated at runtime.
    /// </summary>
    public class CombatFeel : MonoBehaviour
    {
        public static CombatFeel Instance { get; private set; }

        [SerializeField] float shakeDecay = 6f;

        TrailRenderer staffTrail;
        float shakeAmp;
        float hitStopUntil;
        float slowUntil, slowStart, slowScale = 1f;
        bool ownsTime;
        static Material sparkMat;

        void Awake()
        {
            Instance = this;
            ResolveStaffTrail();
        }

        void ResolveStaffTrail()
        {
            var tip = transform.Find("BoStaff/StaffTip");
            if (tip == null)
            {
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    if (t.name == "StaffTip") { tip = t; break; }
            }
            if (tip != null)
                staffTrail = tip.GetComponent<TrailRenderer>();
            if (staffTrail != null)
                staffTrail.emitting = false;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (ownsTime)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }

        void Update()
        {
            float now = Time.unscaledTime;
            float target = 1f;
            if (now < hitStopUntil) target = 0.05f;
            else if (now < slowUntil)
            {
                // Hold the slow-down, then ease back to real time over the last third.
                float u = Mathf.InverseLerp(slowStart, slowUntil, now);
                target = u < 0.66f ? slowScale : Mathf.Lerp(slowScale, 1f, Mathf.SmoothStep(0f, 1f, (u - 0.66f) / 0.34f));
            }

            if (target < 0.999f)
            {
                if (Time.timeScale > 0f || ownsTime)
                {
                    Time.timeScale = target;
                    Time.fixedDeltaTime = 0.02f * target;
                    ownsTime = true;
                }
            }
            else if (ownsTime)
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
                ownsTime = false;
            }
        }

        void LateUpdate()
        {
            if (shakeAmp > 0.001f)
            {
                float t = Time.unscaledTime * 37f;
                SimpleFollowCamera.ShakeOffset = new Vector3(
                    (Mathf.PerlinNoise(t, 0.3f) - 0.5f),
                    (Mathf.PerlinNoise(0.7f, t) - 0.5f),
                    0f) * (2f * shakeAmp);
                shakeAmp = Mathf.Lerp(shakeAmp, 0f, shakeDecay * Time.unscaledDeltaTime);
            }
            else
            {
                SimpleFollowCamera.ShakeOffset = Vector3.zero;
            }
        }

        /// <summary>Called on every attack (even a miss): staff arc trail when a staff is equipped.</summary>
        public void OnSwing()
        {
            if (staffTrail == null)
                ResolveStaffTrail();
            if (staffTrail != null)
                StartCoroutine(TrailPulse());
        }

        IEnumerator TrailPulse()
        {
            staffTrail.emitting = true;
            yield return new WaitForSeconds(0.28f);
            if (staffTrail != null)
                staffTrail.emitting = false;
        }

        public void OnHitConnect(Vector3 point, HitKind kind)
        {
            switch (kind)
            {
                case HitKind.Light:
                    HitStop(0.045f); Shake(0.13f);
                    SparkBurst(point, new Color(0.3f, 0.95f, 1f), 14);
                    break;
                case HitKind.Heavy:
                    HitStop(0.075f); Shake(0.24f); SimpleFollowCamera.Punch(-2.5f);
                    SparkBurst(point, new Color(1f, 0.55f, 0.15f), 26);
                    break;
                case HitKind.Knockdown:
                    HitStop(0.1f); Shake(0.38f); SimpleFollowCamera.Punch(-4f);
                    SparkBurst(point, new Color(1f, 0.45f, 0.1f), 40);
                    break;
                default:
                    HitStop(0.18f); Shake(0.6f); SimpleFollowCamera.Punch(-7f);
                    SparkBurst(point, new Color(1f, 0.85f, 0.25f), 70);
                    break;
            }
            ImpactFlash(point, kind);
            CombatAudio.Impact(point, kind);
        }

        public void OnDodge()
        {
            AfterimageEffect.SpawnGhosts(gameObject, 4);
            Shake(0.06f);
        }

        public void HitStop(float seconds)
        {
            hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + seconds);
        }

        public void SlowMo(float scale, float realSeconds)
        {
            slowStart = Time.unscaledTime;
            slowUntil = Time.unscaledTime + realSeconds;
            slowScale = scale;
        }

        public void Shake(float amp)
        {
            shakeAmp = Mathf.Max(shakeAmp, amp);
        }

        // ------------------------------------------------------ static FX

        static void ImpactFlash(Vector3 pos, HitKind kind)
        {
            var go = new GameObject("ImpactFlash");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = kind == HitKind.Light ? new Color(0.4f, 0.9f, 1f) : new Color(1f, 0.6f, 0.25f);
            l.range = kind == HitKind.Light ? 3f : 5.5f;
            l.intensity = kind == HitKind.Light ? 3f : 6f;
            Object.Destroy(go, 0.07f);
        }

        public static void SparkBurst(Vector3 pos, Color color, int count)
        {
            var go = new GameObject("SparkBurst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            main.startColor = color;
            main.gravityModifier = 1.2f;
            main.loop = false;
            main.duration = 0.5f;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = SparkMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.08f;

            ps.Play();
            Destroy(go, 1.2f);
        }

        static Material SparkMaterial()
        {
            if (sparkMat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                             ?? Shader.Find("Particles/Standard Unlit")
                             ?? Shader.Find("Universal Render Pipeline/Unlit");
                sparkMat = new Material(shader);
                if (sparkMat.HasProperty("_BaseColor"))
                    sparkMat.SetColor("_BaseColor", Color.white * 2f);
            }
            return sparkMat;
        }
    }
}
