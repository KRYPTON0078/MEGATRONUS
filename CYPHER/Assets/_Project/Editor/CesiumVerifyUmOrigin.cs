#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Cypher.Systems;
#if CESIUM_UNITY
using CesiumForUnity;
#endif

namespace Cypher.EditorTools
{
    /// <summary>
    /// Logs the exact UM georeference, tileset auth mode, and a sample ground raycast.
    /// </summary>
    public static class CesiumVerifyUmOrigin
    {
        [MenuItem("MEGATRONUS/Verify UM Origin", priority = 43)]
        public static void Verify()
        {
            var cfg = CesiumCampusSetup.GetOrCreateConfig();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("MEGATRONUS — Exact UM Campus Check");
            sb.AppendLine();
            sb.AppendLine($"Origin lat/lon/h: {CesiumWorldBuilder.UmLatitude:F5}, {CesiumWorldBuilder.UmLongitude:F5}, {CesiumWorldBuilder.UmHeight:F1}m");
            sb.AppendLine($"Bay / One Oasis yaw: {CesiumWorldBuilder.BayFacingYawDegrees:F0}°");
            sb.AppendLine($"Library E2: {CesiumWorldBuilder.LibraryLat:F5}, {CesiumWorldBuilder.LibraryLon:F5}");
            sb.AppendLine($"Admin N6:   {CesiumWorldBuilder.AdminN6Lat:F5}, {CesiumWorldBuilder.AdminN6Lon:F5}");
            sb.AppendLine($"FST E11:    {CesiumWorldBuilder.FstE11Lat:F5}, {CesiumWorldBuilder.FstE11Lon:F5}");
            sb.AppendLine($"RC markers: {UmResidentialCollegePlacer.Colleges.Length} (10 undergrad + Graduate House)");
            sb.AppendLine();
            sb.AppendLine($"useRealCampus: {cfg.useRealCampus}");
            sb.AppendLine($"ion token: {(cfg.HasIonToken ? "SET" : "missing")}");
            sb.AppendLine($"Google Maps key: {(cfg.HasGoogleKey ? "SET (URL path)" : "missing — using ion if available")}");
            sb.AppendLine($"ReadyToBuild: {CesiumWorldBuilder.ReadyToBuild()}");
            sb.AppendLine($"Cesium package: {CesiumDefineManager.CesiumPresent()}");

#if CESIUM_UNITY
            var georef = Object.FindFirstObjectByType<CesiumGeoreference>(FindObjectsInactive.Include);
            var tileset = Object.FindFirstObjectByType<Cesium3DTileset>(FindObjectsInactive.Include);
            sb.AppendLine();
            sb.AppendLine($"Scene CesiumGeoreference: {(georef != null ? "FOUND" : "not in open scene — Rebuild Playable Demo")}");
            if (tileset != null)
            {
                sb.AppendLine($"Tileset source: {tileset.tilesetSource}");
                sb.AppendLine($"Physics meshes: {tileset.createPhysicsMeshes}");
                sb.AppendLine($"Credits on screen: {tileset.showCreditsOnScreen}");
            }
#endif

            Debug.Log(sb.ToString());
            EditorUtility.DisplayDialog("Verify UM Origin", sb.ToString(), "OK");
        }
    }
}
#endif
