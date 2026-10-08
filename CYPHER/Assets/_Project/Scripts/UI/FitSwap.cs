using UnityEngine;

namespace Cypher.UI
{
    /// <summary>
    /// Ch1 youth stub: day fit vs glowing night cyber-fit across all body renderers.
    /// </summary>
    public class FitSwap : MonoBehaviour
    {
        [SerializeField] Renderer[] targetRenderers;
        [SerializeField] Color dayColor = new Color(0.18f, 0.2f, 0.24f);
        [SerializeField] Color nightCyberColor = new Color(0.05f, 0.85f, 1f);
        [SerializeField] bool nightFit;

        void Reset()
        {
            targetRenderers = GetComponentsInChildren<Renderer>();
        }

        void Awake()
        {
            if (targetRenderers == null || targetRenderers.Length == 0)
                targetRenderers = GetComponentsInChildren<Renderer>();
            Apply();
        }

        public void SetNightFit(bool on)
        {
            nightFit = on;
            Apply();
        }

        public void Toggle()
        {
            nightFit = !nightFit;
            Apply();
        }

        void Apply()
        {
            if (targetRenderers == null)
                return;

            foreach (var r in targetRenderers)
            {
                if (r == null)
                    continue;

                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                Color c = nightFit ? nightCyberColor : dayColor;
                block.SetColor("_BaseColor", c);
                block.SetColor("_Color", c);
                block.SetColor("_EmissionColor", nightFit ? nightCyberColor * 3f : Color.black);
                r.SetPropertyBlock(block);
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F))
                Toggle();
        }
    }
}
