var mm = Cypher.Systems.MissionManager.Instance;
if (mm == null) return "no mission manager";
mm.BeginPartOne();
return "step=" + mm.Step;
