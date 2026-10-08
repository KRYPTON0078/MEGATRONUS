using UnityEngine;
using Cypher.Core;
#if CESIUM_UNITY
using CesiumForUnity;
#endif

namespace Cypher.EditorTools
{
    /// <summary>
    /// Places all 10 UM undergraduate Residential Colleges (+ Graduate House)
    /// as globe-anchored labeled markers with visit triggers.
    /// </summary>
    public static class UmResidentialCollegePlacer
    {
        // Approximate WGS84 pins for the western RC cluster (OSM / campus map).
        // Tuned so labels sit on real photogrammetry when Cesium tiles stream.
        public static readonly (string name, double lat, double lon)[] Colleges =
        {
            ("Chao Kuang Piu College", 22.12455, 113.54355),
            ("Cheng Yu Tung College", 22.12485, 113.54395),
            ("Cheong Kun Lun College", 22.12515, 113.54370),
            ("Choi Kai Yau College", 22.12440, 113.54425),
            ("Henry Fok Pearl Jubilee College", 22.12545, 113.54410),
            ("Lui Che Woo College", 22.12420, 113.54390),
            ("Ma Man Kei and Lo Pak Sam College", 22.12570, 113.54385),
            ("Moon Chun Memorial College", 22.12470, 113.54450),
            ("Shiu Pong College", 22.12500, 113.54455),
            ("Stanley Ho East Asia College", 22.12530, 113.54470),
            ("Graduate House", 22.12610, 113.54420),
        };

        public static void PlaceAll()
        {
            string home = HomeCollegePrefs.Get();
            int count = 0;

            foreach (var (name, lat, lon) in Colleges)
            {
                var go = CreateMarker(name, name == home);
                CesiumWorldBuilder.AnchorAt(go, lat, lon, 2.0, keepAnchor: true);
                count++;
            }

            Debug.Log($"[MEGATRONUS] Placed {count} RC markers (home = {home}).");
        }

        static GameObject CreateMarker(string name, bool isHome)
        {
            var root = new GameObject("RC_" + Sanitize(name));

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Pole";
            pole.transform.SetParent(root.transform, false);
            pole.transform.localScale = new Vector3(0.12f, 1.2f, 0.12f);
            pole.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            Object.DestroyImmediate(pole.GetComponent<Collider>());

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "Beacon";
            beacon.transform.SetParent(root.transform, false);
            beacon.transform.localScale = Vector3.one * (isHome ? 0.55f : 0.35f);
            beacon.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            Object.DestroyImmediate(beacon.GetComponent<Collider>());

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            Color c = isHome ? new Color(0.2f, 1f, 0.85f) : new Color(0.95f, 0.55f, 0.15f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", c * 2f);
            }
            pole.GetComponent<Renderer>().sharedMaterial = mat;
            beacon.GetComponent<Renderer>().sharedMaterial = mat;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            var tm = labelGo.AddComponent<TextMesh>();
            tm.text = isHome ? name + "  ★ HOME" : name;
            tm.fontSize = 48;
            tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            labelGo.AddComponent<Cypher.UI.BillboardFacingCamera>();

            var zone = root.AddComponent<SphereCollider>();
            zone.isTrigger = true;
            zone.radius = 8f;
            zone.center = new Vector3(0f, 1f, 0f);
            var visit = root.AddComponent<Cypher.Systems.RcVisitZone>();
            visit.collegeName = name;
            visit.isHome = isHome;

            return root;
        }

        static string Sanitize(string name)
        {
            var chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
            return new string(chars);
        }
    }
}
