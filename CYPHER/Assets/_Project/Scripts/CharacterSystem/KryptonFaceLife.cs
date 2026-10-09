using System.Collections.Generic;
using UnityEngine;

namespace Cypher.CharacterSystem
{
    /// <summary>
    /// Keeps a MetaHuman face alive: natural blinks (with occasional doubles) through whichever blink
    /// blendshapes the export carries (ARKit "eyeBlinkLeft" or MetaHuman "eye_blink_L" style names).
    /// </summary>
    public class KryptonFaceLife : MonoBehaviour
    {
        public Vector2 blinkInterval = new Vector2(2.2f, 5.5f);
        public float blinkDuration = 0.16f;

        readonly List<(SkinnedMeshRenderer r, int index)> blinkShapes = new List<(SkinnedMeshRenderer, int)>();
        float nextBlink, blinkStart = -1f;
        bool doubleBlink;

        void Start()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = r.sharedMesh;
                if (mesh == null) continue;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string n = mesh.GetBlendShapeName(i).ToLowerInvariant();
                    if (n.Contains("blink")) blinkShapes.Add((r, i));
                }
            }
            if (blinkShapes.Count == 0) enabled = false;
            nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
        }

        void Update()
        {
            if (blinkStart < 0f && Time.time >= nextBlink)
            {
                blinkStart = Time.time;
                doubleBlink = Random.value < 0.15f;
            }
            float w = 0f;
            if (blinkStart >= 0f)
            {
                float t = (Time.time - blinkStart) / blinkDuration;
                if (t >= 1f)
                {
                    blinkStart = doubleBlink ? Time.time + 0.08f : -1f;
                    doubleBlink = false;
                    nextBlink = Time.time + Random.Range(blinkInterval.x, blinkInterval.y);
                }
                else if (t > 0f)
                {
                    // Fast close, slower open.
                    w = t < 0.4f ? t / 0.4f : 1f - (t - 0.4f) / 0.6f;
                }
            }
            foreach (var (r, i) in blinkShapes) r.SetBlendShapeWeight(i, w * 100f);
        }
    }
}
