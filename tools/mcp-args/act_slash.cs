var p = GameObject.FindWithTag("Player");
p.GetComponentInChildren<Animator>().SetTrigger("AttackHeavy");
return "slash triggered";
