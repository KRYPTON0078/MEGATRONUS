using UnityEngine;
using Cypher.Player;

namespace Cypher.CharacterSystem
{
    /// <summary>
    /// Runtime shader animation for modular parts: emissive cyber-trim channels
    /// pulse with the power states (Estado de Aco = cyan surge, Ruptura = iron-red
    /// overload), and shadow casters are trimmed on distant parts (cheap LOD1).
    /// Everything through MaterialPropertyBlocks - zero material instances.
    /// </summary>
    public class CharacterShaderDriver : MonoBehaviour
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] float pulseSpeed = 3.2f;
        [SerializeField] float shadowTrimDistance = 22f;

        ModularCharacterRig rig;
        Transform cam;

        void Start()
        {
            rig = GetComponent<ModularCharacterRig>();
            cam = Camera.main != null ? Camera.main.transform : null;
        }

        void LateUpdate()
        {
            if (rig == null) return;

            bool aco = EstadoDeAco.Instance != null && EstadoDeAco.Instance.IsActive;
            bool ruptura = RupturaController.Instance != null && RupturaController.Instance.IsActive;

            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * pulseSpeed);
            bool farAway = cam != null &&
                (cam.position - transform.position).sqrMagnitude > shadowTrimDistance * shadowTrimDistance;

            foreach (var part in rig.LiveParts)
            {
                if (part.def == null) continue;

                foreach (var r in part.renderers)
                {
                    if (r == null) continue;
                    // LOD1 shadow trim.
                    if (part.def.trimShadowsAtDistance)
                        r.shadowCastingMode = farAway
                            ? UnityEngine.Rendering.ShadowCastingMode.Off
                            : UnityEngine.Rendering.ShadowCastingMode.On;

                    if (!part.def.pulseWithPowerStates || part.def.emissiveIntensity <= 0f)
                        continue;

                    // Power-state emissive channel.
                    Color emissive = part.def.emissiveColor * (part.def.emissiveIntensity * pulse);
                    if (ruptura) emissive = new Color(1f, 0.12f, 0.05f) * (part.def.emissiveIntensity * (1.4f + pulse));
                    else if (aco) emissive = new Color(0.4f, 0.9f, 1f) * (part.def.emissiveIntensity * (1.2f + pulse));

                    var block = new MaterialPropertyBlock();
                    r.GetPropertyBlock(block);
                    block.SetColor(EmissionId, emissive);
                    r.SetPropertyBlock(block);
                }
            }
        }
    }
}
