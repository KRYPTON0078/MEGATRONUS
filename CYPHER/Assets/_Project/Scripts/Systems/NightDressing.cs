using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Builds the night set around the fountain plaza at runtime: neon signage with coloured
    /// spill light, sodium/cyan lamp posts with visible beams, a flickering hologram of the
    /// Selo over the fountain and low ground mist. Parented to this transform so it follows
    /// the plaza marker when the real ground settles.
    /// </summary>
    public class NightDressing : MonoBehaviour
    {
        static readonly Color Cyan = new Color(0.1f, 0.95f, 1f);
        static readonly Color Magenta = new Color(1f, 0.15f, 0.65f);
        static readonly Color Amber = new Color(1f, 0.62f, 0.25f);
        static readonly Color Violet = new Color(0.6f, 0.3f, 1f);

        Transform holo;
        Material holoMat;
        Light holoLight;
        Color holoBase;
        Font font;
        Material textMat;

        void Start()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var pole = NightFx.Dark(new Color(0.06f, 0.065f, 0.075f), 0.6f);

            Sign("FST // E11", new Vector3(-11.5f, 0f, 4f), 8f, Cyan, pole);
            Sign("ESSENCIA", new Vector3(12f, 0f, 6f), -10f, Magenta, pole);
            Sign("BIBLIOTECA  >>", new Vector3(-9f, 0f, -11f), 12f, Amber, pole);
            Sign("CURFEW 23:00", new Vector3(10f, 0f, -10f), -6f, Violet, pole);

            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f + 0.3f;
                var p = new Vector3(Mathf.Cos(a) * 15.5f, 0f, Mathf.Sin(a) * 15.5f);
                Lamp(p, i % 3 == 0 ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.7f, 0.4f), pole);
            }

            Hologram();
            Mist();
        }

        void Sign(string text, Vector3 local, float yaw, Color color, Material poleMat)
        {
            var root = new GameObject("Neon_" + text);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = local;
            // Front (-Z, where the tubes sit) faces the fountain.
            root.transform.localRotation = Quaternion.LookRotation(new Vector3(local.x, 0f, local.z).normalized)
                                           * Quaternion.Euler(0f, yaw, 0f);

            float w = Mathf.Max(3.2f, text.Length * 0.36f), h = 1.05f, y = 3.1f;
            Box(root.transform, "PoleL", new Vector3(-w * 0.42f, y * 0.5f, 0f), new Vector3(0.12f, y, 0.12f), poleMat);
            Box(root.transform, "PoleR", new Vector3(w * 0.42f, y * 0.5f, 0f), new Vector3(0.12f, y, 0.12f), poleMat);
            Box(root.transform, "Panel", new Vector3(0f, y + h * 0.5f, 0.04f), new Vector3(w, h, 0.08f),
                NightFx.Dark(new Color(0.02f, 0.02f, 0.03f), 0.9f));

            var tube = NightFx.Neon(color, 7f);
            const float t = 0.05f;
            Box(root.transform, "TubeTop", new Vector3(0f, y + h, -0.02f), new Vector3(w, t, t), tube);
            Box(root.transform, "TubeBot", new Vector3(0f, y, -0.02f), new Vector3(w, t, t), tube);
            Box(root.transform, "TubeL", new Vector3(-w * 0.5f, y + h * 0.5f, -0.02f), new Vector3(t, h, t), tube);
            Box(root.transform, "TubeR", new Vector3(w * 0.5f, y + h * 0.5f, -0.02f), new Vector3(t, h, t), tube);

            if (font != null)
            {
                // GUI/Text draws on top of everything by default; depth-test it so the panel hides the far face.
                textMat ??= new Material(font.material) { name = "NeonText" };
                textMat.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                // Both faces, so the sign reads from the street side too; only the camera-facing one renders.
                var faces = root.AddComponent<SignFaces>();
                for (int side = 0; side < 2; side++)
                {
                    var tgo = new GameObject("Text");
                    tgo.transform.SetParent(root.transform, false);
                    tgo.transform.localPosition = new Vector3(0f, y + h * 0.5f, side == 0 ? -0.03f : 0.11f);
                    tgo.transform.localRotation = Quaternion.Euler(0f, side * 180f, 0f);
                    var tm = tgo.AddComponent<TextMesh>();
                    tm.text = text;
                    tm.font = font;
                    tm.fontSize = 96;
                    tm.characterSize = 0.05f;
                    tm.anchor = TextAnchor.MiddleCenter;
                    tm.alignment = TextAlignment.Center;
                    tm.color = Color.Lerp(color, Color.white, 0.35f);
                    tgo.GetComponent<MeshRenderer>().sharedMaterial = textMat;
                    faces.faces[side] = tgo.GetComponent<MeshRenderer>();
                    var size = tgo.GetComponent<MeshRenderer>().bounds.size;
                    float textW = Mathf.Max(size.x, size.z);
                    if (textW > w * 0.9f) tm.characterSize *= w * 0.9f / textW;
                }
            }

            var lgo = new GameObject("Spill");
            lgo.transform.SetParent(root.transform, false);
            lgo.transform.localPosition = new Vector3(0f, y + 0.2f, -1.2f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = 9f;
            l.intensity = 4.5f;
            l.shadows = LightShadows.None;
            root.AddComponent<NeonFlicker>().Init(tube, l, color, 7f);
        }

        void Lamp(Vector3 local, Color color, Material poleMat)
        {
            var root = new GameObject("Lamp");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = local;
            const float h = 5.4f;
            Box(root.transform, "Pole", new Vector3(0f, h * 0.5f, 0f), new Vector3(0.14f, h, 0.14f), poleMat);
            Box(root.transform, "Head", new Vector3(0f, h, 0f), new Vector3(0.7f, 0.12f, 0.36f), poleMat);
            Box(root.transform, "Bulb", new Vector3(0f, h - 0.07f, 0f), new Vector3(0.55f, 0.03f, 0.26f), NightFx.Neon(color, 9f));

            var lgo = new GameObject("Spot");
            lgo.transform.SetParent(root.transform, false);
            lgo.transform.localPosition = new Vector3(0f, h - 0.1f, 0f);
            lgo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.range = 11f;
            l.spotAngle = 78f;
            l.innerSpotAngle = 40f;
            l.intensity = 9f;
            l.shadows = LightShadows.None;

            var cone = new GameObject("Beam");
            cone.transform.SetParent(root.transform, false);
            cone.transform.localPosition = new Vector3(0f, h - 0.12f, 0f);
            cone.AddComponent<MeshFilter>().sharedMesh = NightFx.LightCone(h - 0.1f, 2.7f);
            var mr = cone.AddComponent<MeshRenderer>();
            mr.sharedMaterial = NightFx.Additive(new Color(color.r, color.g, color.b, 0.07f), Texture2D.whiteTexture);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        void Hologram()
        {
            var root = new GameObject("Hologram_Selo");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 4.2f, 0f);
            holo = root.transform;
            holoBase = new Color(0.25f, 0.9f, 1f, 0.35f);
            holoMat = NightFx.Additive(holoBase, Texture2D.whiteTexture);

            for (int i = 0; i < 3; i++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Ring" + i;
                Destroy(ring.GetComponent<Collider>());
                ring.transform.SetParent(root.transform, false);
                float r = 2.6f - i * 0.7f;
                ring.transform.localScale = new Vector3(r, 0.012f, r);
                ring.transform.localRotation = Quaternion.Euler(i * 28f, i * 40f, i * 13f);
                var mr = ring.GetComponent<MeshRenderer>();
                mr.sharedMaterial = holoMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.AddComponent<Spin>().rate = new Vector3(0f, 18f + i * 22f, 0f) * (i % 2 == 0 ? 1f : -1f);
            }

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Seal";
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 0.55f;
            core.GetComponent<MeshRenderer>().sharedMaterial = NightFx.Neon(new Color(0.4f, 1f, 1f), 5f);

            var beam = new GameObject("Beam");
            beam.transform.SetParent(transform, false);
            beam.transform.localPosition = new Vector3(0f, 4.0f, 0f);
            beam.AddComponent<MeshFilter>().sharedMesh = NightFx.LightCone(4f, 1.1f, 20);
            var bmr = beam.AddComponent<MeshRenderer>();
            bmr.sharedMaterial = holoMat;
            bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var lgo = new GameObject("HoloLight");
            lgo.transform.SetParent(root.transform, false);
            holoLight = lgo.AddComponent<Light>();
            holoLight.type = LightType.Point;
            holoLight.color = new Color(0.3f, 0.9f, 1f);
            holoLight.range = 14f;
            holoLight.intensity = 5f;
            holoLight.shadows = LightShadows.None;
        }

        void Mist()
        {
            var go = new GameObject("GroundMist");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            m.startSize = new ParticleSystem.MinMaxCurve(4f, 8f);
            m.startColor = new Color(0.25f, 0.45f, 0.6f, 0.018f);
            m.maxParticles = 70;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.prewarm = true;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(36f, 36f, 0.5f);
            sh.rotation = new Vector3(-90f, 0f, 0f);
            sh.randomDirectionAmount = 1f;
            var em = ps.emission;
            em.rateOverTime = 6f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = NightFx.Additive(Color.white);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

        void Update()
        {
            if (holo == null) return;
            float t = Time.time;
            float glitch = Random.value < 0.015f ? 0.15f : 1f;
            float pulse = (0.75f + 0.25f * Mathf.Sin(t * 2.3f)) * glitch;

            // The hologram turns red while the Warden is loose.
            bool boss = MissionManager.Instance != null && MissionManager.Instance.Step == Ch1Step.HuntBoss;
            var target = boss ? new Color(1f, 0.18f, 0.3f, 0.4f) : new Color(0.25f, 0.9f, 1f, 0.35f);
            holoBase = Color.Lerp(holoBase, target, Time.deltaTime * 1.5f);
            holoMat.SetColor("_BaseColor", new Color(holoBase.r, holoBase.g, holoBase.b, holoBase.a * pulse));
            holoLight.color = holoBase;
            holoLight.intensity = 5f * pulse;
            holo.localPosition = new Vector3(0f, 4.2f + Mathf.Sin(t * 0.8f) * 0.12f, 0f);
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        class Spin : MonoBehaviour
        {
            public Vector3 rate;
            void Update() => transform.Rotate(rate * Time.deltaTime, Space.Self);
        }
    }

    /// <summary>TextMesh ignores depth and culling, so the face turned away from the camera is hidden.</summary>
    public class SignFaces : MonoBehaviour
    {
        public readonly MeshRenderer[] faces = new MeshRenderer[2];

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || faces[0] == null || faces[1] == null) return;
            bool front = Vector3.Dot(cam.transform.position - transform.position, transform.forward) < 0f;
            faces[0].enabled = front;
            faces[1].enabled = !front;
        }
    }

    /// <summary>Old-tube neon: steady with the occasional stutter.</summary>
    public class NeonFlicker : MonoBehaviour
    {
        Material tube;
        Light spill;
        Color color;
        float intensity, nextGlitch, glitchUntil;

        public void Init(Material m, Light l, Color c, float i)
        {
            tube = m; spill = l; color = c; intensity = i;
            nextGlitch = Time.time + Random.Range(3f, 12f);
        }

        void Update()
        {
            if (tube == null) return;
            float k = 1f;
            if (Time.time > nextGlitch)
            {
                glitchUntil = Time.time + Random.Range(0.15f, 0.5f);
                nextGlitch = Time.time + Random.Range(4f, 14f);
            }
            if (Time.time < glitchUntil) k = Random.value < 0.5f ? 0.08f : 1f;
            tube.SetColor("_BaseColor", new Color(color.r * intensity * k, color.g * intensity * k, color.b * intensity * k, 1f));
            spill.intensity = 4.5f * k;
        }
    }
}
