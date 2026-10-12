var found = UnityEngine.Object.FindAnyObjectByType<Cypher.Systems.MissionManager>();
var inst = Cypher.Systems.MissionManager.Instance;
var asmA = typeof(Cypher.Systems.MissionManager).Assembly;
return "instNull=" + (inst == null) + " found=" + (found != null) + " foundStep=" + (found != null ? found.Step.ToString() : "-")
    + " sameType=" + (found != null && found.GetType() == typeof(Cypher.Systems.MissionManager))
    + " asm=" + asmA.GetName().Name + " loc=" + asmA.Location + " foundAsm=" + (found != null ? found.GetType().Assembly.Location : "-");
