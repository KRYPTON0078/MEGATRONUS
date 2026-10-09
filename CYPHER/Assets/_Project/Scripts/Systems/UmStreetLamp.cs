using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>Campus street lamp; featured lamps (Central Avenue) cast real light at night.</summary>
    public class UmStreetLamp : MonoBehaviour
    {
        public bool featured;
        [Tooltip("Lamp head position in local space.")]
        public Vector3 lightOffset = new Vector3(0f, 4.4f, 0f);

        void Start()
        {
            var campus = UmOsmCampus.Instance;
            if (campus == null || !campus.night || !featured) return;
            var go = new GameObject("LampLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = lightOffset;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 120f;
            l.innerSpotAngle = 60f;
            l.range = lightOffset.y * 3.5f;
            l.intensity = 6f;
            l.color = new Color(1f, 0.86f, 0.66f);
            l.shadows = LightShadows.None;
        }
    }
}
