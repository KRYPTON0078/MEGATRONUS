var p = GameObject.FindWithTag("Player");
p.GetComponent<Cypher.Player.KryptonAnimatorDriver>().enabled = false;
var anim = p.GetComponentInChildren<Animator>();
anim.SetFloat("Speed", 3.2f);
anim.SetFloat("LocoRate", 1f);
return "run pose forced";
