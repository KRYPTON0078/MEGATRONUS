var p = GameObject.FindWithTag("Player");
if (p == null) return "no player";
var anim = p.GetComponentInChildren<Animator>();
var head = anim.GetBoneTransform(HumanBodyBones.Head);
Transform eyeL = null, eyeR = null;
foreach (var t in anim.GetComponentsInChildren<Transform>(true))
{
    if (t.name == "FACIAL_L_Eye") eyeL = t;
    if (t.name == "FACIAL_R_Eye") eyeR = t;
}
string s = "player fwd=" + p.transform.forward.ToString("F2") + " model rot=" + anim.transform.localEulerAngles.ToString("F0");
if (eyeL != null && eyeR != null)
{
    var face = ((eyeL.position + eyeR.position) * 0.5f - head.position);
    face.y = 0;
    s += " faceDir=" + face.normalized.ToString("F2") + " eyeL-eyeR=" + (eyeL.position - eyeR.position).ToString("F3");
}
var lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot); var lt = anim.GetBoneTransform(HumanBodyBones.LeftToes);
if (lf != null && lt != null) s += " footDir=" + (lt.position - lf.position).normalized.ToString("F2");
s += " humanScale=" + anim.humanScale.ToString("F2") + " height=" + (head.position.y - p.transform.position.y).ToString("F2");
foreach (var r in anim.GetComponentsInChildren<Renderer>(true))
{
    var mats = r.sharedMaterials;
    for (int i = 0; i < mats.Length; i++)
    {
        var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b, i);
        s += "\n" + r.name + "[" + i + "] " + (mats[i] ? mats[i].name + " (" + mats[i].shader.name + ")" : "null") + " tint=" + (b.isEmpty ? "-" : b.GetColor("_BaseColor").ToString("F2"));
    }
}
return s;
