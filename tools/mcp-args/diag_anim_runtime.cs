var k = GameObject.FindWithTag("Player");
if (k == null) return "no player";
var anim = k.GetComponentInChildren<Animator>();
var sb = new System.Text.StringBuilder("player=" + k.name + " pos=" + k.transform.position.ToString("F2"));
sb.Append(" human=" + anim.isHuman + " avatarValid=" + (anim.avatar != null && anim.avatar.isValid) + " layers=" + anim.layerCount);
foreach (var s in new[] { "Locomotion", "Jump", "Dodge", "Die" })
    if (anim.GetCurrentAnimatorStateInfo(0).IsName(s)) sb.Append(" base=" + s);
foreach (var s in new[] { "Empty", "Attack", "AttackHeavy", "Hit" })
    if (anim.layerCount > 1 && anim.GetCurrentAnimatorStateInfo(1).IsName(s)) sb.Append(" upper=" + s);
sb.Append(" Speed=" + anim.GetFloat("Speed").ToString("F2") + " LocoRate=" + anim.GetFloat("LocoRate").ToString("F2"));
var head = anim.GetBoneTransform(HumanBodyBones.Head);
var lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
var hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
sb.Append(" headY=" + (head.position.y - k.transform.position.y).ToString("F2") + " footY=" + (lf.position.y - k.transform.position.y).ToString("F3"));
sb.Append(" staffParent=" + (k.transform.Find("Model") != null && hand != null && hand.GetComponentInChildren<TrailRenderer>() != null ? "RightHand" : "other"));
var ik = k.GetComponentInChildren<Cypher.Player.KryptonBodyIK>();
var rag = k.GetComponent<Cypher.Player.KryptonRagdoll>();
sb.Append(" bodyIK=" + (ik != null && ik.isActiveAndEnabled) + " ragdoll=" + (rag != null));
return sb.ToString();
