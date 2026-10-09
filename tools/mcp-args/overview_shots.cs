var sb = new System.Text.StringBuilder();
var dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Logs"));
var p = GameObject.FindWithTag("Player");
Vector3 c = p ? p.transform.position : Vector3.zero;
Vector3[][] views = new Vector3[][] {
    new Vector3[] { c + new Vector3(0f, 300f, -260f), c + new Vector3(0f, 0f, 120f) },
    new Vector3[] { c + new Vector3(0f, 1.7f, -4f), c + new Vector3(0f, 1.5f, 60f) },
    new Vector3[] { c + new Vector3(-30f, 45f, -60f), c + new Vector3(0f, 0f, 40f) },
};
string[] names = { "diag_overview.png", "diag_street.png", "diag_mid.png" };
var go = new GameObject("DiagCam");
var cam = go.AddComponent<Camera>();
cam.nearClipPlane = 0.1f; cam.farClipPlane = 8000f; cam.fieldOfView = 60f;
var rt = new RenderTexture(1280, 720, 24);
cam.targetTexture = rt;
for (int i = 0; i < views.Length; i++)
{
    go.transform.position = views[i][0];
    go.transform.LookAt(views[i][1]);
    cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
    tex.Apply();
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, names[i]), tex.EncodeToPNG());
    UnityEngine.Object.Destroy(tex);
    sb.AppendLine("wrote " + names[i] + " from " + views[i][0]);
}
RenderTexture.active = null;
cam.targetTexture = null;
UnityEngine.Object.Destroy(rt);
UnityEngine.Object.Destroy(go);
var hits = Physics.RaycastAll(new Vector3(c.x, 400f, c.z), Vector3.down, 800f);
foreach (var h in hits) sb.AppendLine("hit y=" + h.point.y.ToString("F2") + " " + h.collider.GetType().Name + " " + h.collider.name);
return sb.ToString();
