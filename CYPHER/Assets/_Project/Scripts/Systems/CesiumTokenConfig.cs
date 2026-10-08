using UnityEngine;

namespace Cypher.Systems
{
    /// <summary>
    /// Stores Cesium ion token and/or Google Maps API key for real UM campus streaming.
    /// Created/edited via MEGATRONUS -> Set Cesium ion Token / Set Google Maps API Key.
    /// </summary>
    public class CesiumTokenConfig : ScriptableObject
    {
        [Tooltip("Cesium ion access token (free account at ion.cesium.com).")]
        public string ionAccessToken = "";

        [Tooltip("Google Maps Platform API key with Map Tiles API enabled (video URL path).")]
        public string googleMapsApiKey = "";

        [Tooltip("Stream the real University of Macau via Google Photorealistic 3D Tiles when a credential is present.")]
        public bool useRealCampus = true;

        public bool HasGoogleKey => !string.IsNullOrWhiteSpace(googleMapsApiKey);
        public bool HasIonToken => !string.IsNullOrWhiteSpace(ionAccessToken);
        public bool IsReady => useRealCampus && (HasGoogleKey || HasIonToken);

        public static CesiumTokenConfig LoadOrNull()
        {
            return Resources.Load<CesiumTokenConfig>("CesiumTokenConfig");
        }
    }
}
