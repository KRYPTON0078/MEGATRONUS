var p = GameObject.FindWithTag("Player");
bool ok = p.GetComponent<Cypher.Player.KryptonRagdoll>().Activate(-p.transform.forward);
return "ragdoll=" + ok + " bodies=" + p.GetComponentsInChildren<Rigidbody>().Length;
