// Play mode only: spawns skin / eye / hair test spheres in front of the camera so every variant compiles and renders.
var cam = UnityEngine.Camera.main;
var root = new UnityEngine.GameObject("ShaderShowcase");
string[] names = { "MEGATRONUS/Skin", "MEGATRONUS/Eye", "MEGATRONUS/Hair" };
UnityEngine.Color[] tints = { new UnityEngine.Color(0.85f, 0.62f, 0.5f), new UnityEngine.Color(0.95f, 0.95f, 0.95f), new UnityEngine.Color(0.3f, 0.2f, 0.12f) };
for (int k = 0; k < 3; k++)
{
    var go = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Sphere);
    UnityEngine.Object.Destroy(go.GetComponent<UnityEngine.Collider>());
    go.transform.SetParent(root.transform, false);
    go.transform.position = cam.transform.position + cam.transform.forward * 2.2f + cam.transform.right * ((k - 1) * 0.75f) - cam.transform.up * 0.1f;
    go.transform.localScale = UnityEngine.Vector3.one * 0.6f;
    var m = new UnityEngine.Material(UnityEngine.Shader.Find(names[k]));
    m.SetColor("_BaseColor", tints[k]);
    go.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = m;
}
return "showcase at " + root.transform.GetChild(1).position;
