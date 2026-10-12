var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "Rain", "Splash" })
{
    var go = UnityEngine.GameObject.Find(n);
    if (go == null) { sb.Append(n + " missing\n"); continue; }
    var ps = go.GetComponent<UnityEngine.ParticleSystem>();
    var arr = new UnityEngine.ParticleSystem.Particle[6];
    int c = ps.GetParticles(arr);
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    sb.Append(n + " count=" + ps.particleCount + " mode=" + r.renderMode + " pos=" + go.transform.position + " rot=" + go.transform.rotation.eulerAngles + " shapeRot=" + ps.shape.rotation + " shapeScale=" + ps.shape.scale + "\n");
    for (int i = 0; i < c; i++) sb.Append("   v=" + arr[i].velocity + " size=" + arr[i].startSize + " p=" + arr[i].position + "\n");
}
var cam = UnityEngine.Camera.main;
sb.Append("cam=" + cam.transform.position + " fwd=" + cam.transform.forward + " hdr=" + cam.allowHDR);
return sb.ToString();
