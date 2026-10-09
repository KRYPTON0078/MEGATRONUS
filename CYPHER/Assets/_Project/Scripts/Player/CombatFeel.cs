using System.Collections;
using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Wukong-style combat juice on Krypton: hit-stop, camera shake, spark
    /// bursts at the hit point, staff swing trail. All effects are generated at
    /// runtime - no external assets.
    /// </summary>
    public class CombatFeel : MonoBehaviour
    {
        public static CombatFeel Instance { get; private set; }

        [SerializeField] float shakeDecay = 6f;

        TrailRenderer staffTrail;
        float shakeAmp;
        bool hitStopRunning;
        static Material sparkMat;

        void Awake()
        {
            Instance = this;
            ResolveStaffTrail();
        }

        /// <summary>
        /// The staff may be procedurally attached (old path) OR runtime-assembled by
        /// ModularCharacterRig after this Awake - so resolve lazily and retry on swing.
        /// </summary>
        void ResolveStaffTrail()
        {
            var tip = transform.Find("BoStaff/StaffTip");
            if (tip == null)
            {
                // Mixamo body / modular part: staff may be nested anywhere below us.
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

        /// <summary>Called on every attack input (even a miss): staff arc trail.</summary>
        public void OnSwing()
        {
            if (staffTrail == null)
                ResolveStaffTrail(); // staff may have been runtime-assembled after Awake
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

        /// <summary>Called when an attack connects.</summary>
        public void OnHitConnect(Vector3 point, bool heavy, int comboIndex)
        {
            bool finisher = comboIndex >= 3 || heavy;
            HitStop(finisher ? 0.09f : 0.055f);
            Shake(finisher ? 0.35f : 0.18f);
            SparkBurst(point, finisher
                ? new Color(1f, 0.75f, 0.2f)
                : new Color(0.3f, 0.95f, 1f), finisher ? 34 : 18);
        }

        public void OnDodge()
        {
            AfterimageEffect.SpawnGhosts(gameObject, 4);
            Shake(0.08f);
        }

        public void HitStop(float seconds)
        {
            if (!hitStopRunning && Time.timeScale > 0.5f)
                StartCoroutine(HitStopRoutine(seconds));
        }

        IEnumerator HitStopRoutine(float seconds)
        {
            hitStopRunning = true;
            float prev = Time.timeScale;
            Time.timeScale = 0.04f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = prev;
            hitStopRunning = false;
        }

        public void Shake(float amp)
        {
            shakeAmp = Mathf.Max(shakeAmp, amp);
        }

        // ------------------------------------------------------ static FX

        public static void SparkBurst(Vector3 pos, Color color, int count)
        {
            var go = new GameObject("SparkBurst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            // New systems start playing immediately; duration can only be set while stopped.
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            main.startColor = color;
            main.gravityModifier = 1.2f;
            main.loop = false;
            main.duration = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = SparkMaterial(color);
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.08f;

            ps.Play();
            Destroy(go, 1.2f);
        }

        static Material SparkMaterial(Color color)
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
