using UnityEngine;

namespace Cypher.Player
{
    /// <summary>
    /// Screen-readable power visuals for Estado de Aço (chrome/cyan) and Ruptura (iron-red).
    /// </summary>
    public class PowerVisualFx : MonoBehaviour
    {
        [SerializeField] Color acoTint = new Color(0.6f, 0.85f, 1f, 0.25f);
        [SerializeField] Color rupturaTint = new Color(1f, 0.15f, 0.08f, 0.4f);
        [SerializeField] Renderer[] bodyRenderers;

        Color[] _baseColors;
        bool _aco;
        bool _ruptura;

        void Awake()
        {
            if (bodyRenderers == null || bodyRenderers.Length == 0)
                bodyRenderers = GetComponentsInChildren<Renderer>();

            _baseColors = new Color[bodyRenderers.Length];
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] != null && bodyRenderers[i].sharedMaterial != null)
                    _baseColors[i] = bodyRenderers[i].sharedMaterial.HasProperty("_BaseColor")
                        ? bodyRenderers[i].sharedMaterial.GetColor("_BaseColor")
                        : bodyRenderers[i].sharedMaterial.color;
            }
        }

        void OnEnable()
        {
            if (EstadoDeAco.Instance != null)
            {
                // polled in Update for simplicity
            }

            if (RupturaController.Instance != null)
            {
                RupturaController.Instance.Activated += OnRupturaOn;
                RupturaController.Instance.Collapsed += OnRupturaOff;
            }
        }

        void OnDisable()
        {
            if (RupturaController.Instance != null)
            {
                RupturaController.Instance.Activated -= OnRupturaOn;
                RupturaController.Instance.Collapsed -= OnRupturaOff;
            }
        }

        void Update()
        {
            bool aco = EstadoDeAco.Instance != null && EstadoDeAco.Instance.IsActive;
            if (aco != _aco)
            {
                _aco = aco;
                ApplyBody();
            }
        }

        void OnRupturaOn()
        {
            _ruptura = true;
            ApplyBody();
        }

        void OnRupturaOff()
        {
            _ruptura = false;
            ApplyBody();
        }

        void ApplyBody()
        {
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                var r = bodyRenderers[i];
                if (r == null)
                    continue;

                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                Color c = _baseColors != null && i < _baseColors.Length ? _baseColors[i] : Color.gray;
                if (_ruptura)
                    c = Color.Lerp(c, rupturaTint, 0.85f);
                else if (_aco)
                    c = Color.Lerp(c, acoTint, 0.7f);

                block.SetColor("_BaseColor", c);
                block.SetColor("_Color", c);
                if (_aco || _ruptura)
                    block.SetColor("_EmissionColor", (_ruptura ? rupturaTint : acoTint) * 2.5f);
                r.SetPropertyBlock(block);
            }
        }

        void OnGUI()
        {
            if (_ruptura)
            {
                var prev = GUI.color;
                GUI.color = new Color(1f, 0.1f, 0.05f, 0.35f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prev;
                GUI.Label(new Rect(20, Screen.height - 60, 400, 40), "RUPTURA — IRON OVERLOAD");
            }
            else if (_aco)
            {
                var prev = GUI.color;
                GUI.color = new Color(0.4f, 0.8f, 1f, 0.12f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prev;
                GUI.Label(new Rect(20, Screen.height - 60, 400, 40), "ESTADO DE AÇO");
            }
        }
    }
}
