using UnityEngine;

namespace Cypher.CharacterSystem
{
    public enum CharacterPartKind
    {
        /// <summary>SkinnedMeshRenderer prefab rebound onto the shared skeleton at runtime.</summary>
        SkinnedMesh,
        /// <summary>Rigid prop (staff, gear) attached to a bone socket.</summary>
        RigidProp,
        /// <summary>No mesh - a material recipe applied to existing renderers matched by name.</summary>
        MaterialRecipe,
    }

    /// <summary>
    /// One row of the character "data table": what to attach, where, with which
    /// shader recipe, and how it behaves memory/LOD-wise. Cyberpunk-style
    /// entity assembly is driven entirely by these definitions.
    /// </summary>
    [CreateAssetMenu(menuName = "MEGATRONUS/Character Part", fileName = "CharacterPart")]
    public class CharacterPartDef : ScriptableObject
    {
        [Header("Identity")]
        public string slotId = "Body";
        public CharacterPartKind kind = CharacterPartKind.SkinnedMesh;

        [Header("Mesh (SkinnedMesh / RigidProp)")]
        [Tooltip("Prefab containing the SkinnedMeshRenderer(s) or the rigid prop hierarchy.")]
        public GameObject meshPrefab;

        [Header("Bone socket (RigidProp)")]
        [Tooltip("Bone name fragment, e.g. RightHand, Spine2, Head. Fuzzy-matched, mixamorig: prefix ignored.")]
        public string socketBone = "";
        public Vector3 localPosition = Vector3.zero;
        public Vector3 localEuler = Vector3.zero;
        public Vector3 localScale = Vector3.one;
        [Tooltip("Fallback local offset from the character root when the socket bone is missing (primitive body).")]
        public Vector3 rootFallbackPosition = Vector3.zero;
        public Vector3 rootFallbackEuler = Vector3.zero;

        [Header("Renderer match (MaterialRecipe)")]
        [Tooltip("Recipe applies to renderers whose name contains this (empty = all body renderers).")]
        public string rendererNameContains = "";

        [Header("Shader recipe (MaterialPropertyBlock - no material instances)")]
        public bool applyRecipe = true;
        public Color baseTint = Color.white;
        [Range(0f, 1f)] public float smoothness = 0.6f;
        [Range(0f, 1f)] public float metallic = 0.2f;
        public Color emissiveColor = Color.black;
        public float emissiveIntensity = 0f;
        [Tooltip("Emissive channel pulses with Estado de Aco / Ruptura power states.")]
        public bool pulseWithPowerStates = false;

        [Header("Memory / LOD hints")]
        [Tooltip("Loaded at assembly time; false = loaded lazily on first EquipPart call.")]
        public bool preload = true;
        [Tooltip("Disable shadow casting on this part beyond LOD0 distance.")]
        public bool trimShadowsAtDistance = false;
        [Tooltip("Approximate footprint, used for logging/budgeting.")]
        public int memoryHintKB = 256;
    }
}
