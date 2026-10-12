using UnityEngine;
using UnityEngine.Rendering;

namespace Cypher.Systems
{
    /// <summary>Runtime materials, textures and procedural audio shared by the night dressing.</summary>
    public static class NightFx
    {
        static Texture2D dot;
        static AudioClip rainLoop, thunder;

        public static Texture2D Dot
        {
            get
            {
                if (dot != null) return dot;
                const int n = 32;
                dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "NightFxDot" };
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    dot.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
                dot.Apply();
                return dot;
            }
        }

        /// <summary>Additive, depth-tested, non-writing: glows, beams, rain streaks.</summary>
        public static Material Additive(Color tint, Texture tex = null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh) { name = "NightFxAdditive" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap", tex != null ? tex : Dot);
            m.SetColor("_BaseColor", tint);
            return m;
        }

        /// <summary>Opaque unlit HDR colour: neon tubes that the night bloom catches.</summary>
        public static Material Neon(Color c, float intensity)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "NightFxNeon" };
            m.SetColor("_BaseColor", new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f));
            return m;
        }

        public static Material Dark(Color c, float smooth)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "NightFxDark" };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0.15f);
            return m;
        }

        /// <summary>Filtered noise hiss; random noise hides the loop seam.</summary>
        public static AudioClip RainLoop
        {
            get
            {
                if (rainLoop != null) return rainLoop;
                int rate = 44100, len = rate * 3;
                var data = new float[len];
                var rng = new System.Random(7);
                float lp = 0f, hp = 0f, prev = 0f;
                for (int i = 0; i < len; i++)
                {
                    float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (w - lp) * 0.35f;
                    hp = 0.97f * (hp + lp - prev);
                    prev = lp;
                    float drop = rng.NextDouble() < 0.0009 ? (float)rng.NextDouble() * 0.6f : 0f;
                    data[i] = hp * 0.5f + drop;
                }
                rainLoop = AudioClip.Create("RainLoop", len, 1, rate, false);
                rainLoop.SetData(data, 0);
                return rainLoop;
            }
        }

        /// <summary>Brown-noise rumble with a sharp crack at the front.</summary>
        public static AudioClip Thunder
        {
            get
            {
                if (thunder != null) return thunder;
                int rate = 44100, len = rate * 4;
                var data = new float[len];
                var rng = new System.Random(13);
                float b = 0f, lp = 0f;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)rate;
                    float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                    b = Mathf.Clamp(b + w * 0.04f, -1f, 1f) * 0.998f;
                    lp += (w - lp) * 0.6f;
                    float crack = t < 0.18f ? lp * (1f - t / 0.18f) * 0.9f : 0f;
                    float env = Mathf.Exp(-t * 0.9f) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 3f, 0.3f));
                    data[i] = Mathf.Clamp(b * 2.2f * env + crack, -1f, 1f);
                }
                thunder = AudioClip.Create("Thunder", len, 1, rate, false);
                thunder.SetData(data, 0);
                return thunder;
            }
        }

        /// <summary>Open cone, apex at origin pointing down -Y; vertex alpha fades toward the floor.</summary>
        public static Mesh LightCone(float height, float radius, int segments = 28)
        {
            var mesh = new Mesh { name = "LightCone" };
            var v = new Vector3[segments * 2];
            var c = new Color[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                v[i] = new Vector3(Mathf.Cos(a) * 0.08f, 0f, Mathf.Sin(a) * 0.08f);
                v[i + segments] = new Vector3(Mathf.Cos(a) * radius, -height, Mathf.Sin(a) * radius);
                c[i] = new Color(1f, 1f, 1f, 0.55f);
                c[i + segments] = new Color(1f, 1f, 1f, 0f);
                int n = (i + 1) % segments, k = i * 6;
                tris[k] = i; tris[k + 1] = n; tris[k + 2] = i + segments;
                tris[k + 3] = n; tris[k + 4] = n + segments; tris[k + 5] = i + segments;
            }
            mesh.vertices = v;
            mesh.colors = c;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
