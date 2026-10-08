using System.Collections.Generic;
using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Wukong-style dodge afterimages: bakes ghost copies of the character's
    /// meshes that fade out over ~0.4s.
    /// </summary>
    public class AfterimageEffect : MonoBehaviour
    {
        static Material ghostMat;

        readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        float life;
        float maxLife;

        public static void SpawnGhosts(GameObject source, int count)
        {
            for (int i = 0; i < count; i++)
                SpawnOne(source, 0.28f + i * 0.06f);
        }

        static void SpawnOne(GameObject source, float lifetime)
        {
            var root = new GameObject("Afterimage");
            root.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            var fx = root.AddComponent<AfterimageEffect>();
            fx.maxLife = fx.life = lifetime;

            // Static meshes (primitive fallback body + staff).
            foreach (var mf in source.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null)
                    continue;
                var ghost = new GameObject("g");
                ghost.transform.SetParent(root.transform, false);
                ghost.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
                ghost.transform.localScale = mf.transform.lossyScale;
                ghost.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = ghost.AddComponent<MeshRenderer>();
                mr.sharedMaterial = GhostMaterial();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fx.renderers.Add(mr);
            }

            // Skinned meshes (Mixamo body) - bake current pose.
            foreach (var smr in source.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                smr.BakeMesh(baked);
                var ghost = new GameObject("g");
                ghost.transform.SetParent(root.transform, false);
                ghost.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                ghost.AddComponent<MeshFilter>().mesh = baked;
                var mr = ghost.AddComponent<MeshRenderer>();
                mr.sharedMaterial = GhostMaterial();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fx.renderers.Add(mr);
            }
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float a = life / maxLife;
            var block = new MaterialPropertyBlock();
            var c = new Color(0.2f, 0.9f, 1f, 0.5f * a);
            block.SetColor("_BaseColor", c);
            foreach (var r in renderers)
                if (r != null)
                    r.SetPropertyBlock(block);
        }

        static Material GhostMaterial()
        {
            if (ghostMat != null)
                return ghostMat;

            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            ghostMat = new Material(shader);
            if (ghostMat.HasProperty("_BaseColor"))
                ghostMat.SetColor("_BaseColor", new Color(0.2f, 0.9f, 1f, 0.5f));
            // Transparent surface for URP Unlit.
            if (ghostMat.HasProperty("_Surface"))
            {
                ghostMat.SetFloat("_Surface", 1f);
                ghostMat.SetFloat("_ZWrite", 0f);
                ghostMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                ghostMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                ghostMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                ghostMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                ghostMat.SetOverrideTag("RenderType", "Transparent");
            }
            return ghostMat;
        }
    }
}
