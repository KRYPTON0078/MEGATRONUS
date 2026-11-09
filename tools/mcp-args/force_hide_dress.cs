var sw = UnityEngine.Object.FindAnyObjectByType<Cypher.Systems.CampusWorldSwitch>();
if (sw == null) return "no switch";
// Call private HideDressingOnly via reflection so we can verify without waiting for ground ready.
var m = typeof(Cypher.Systems.CampusWorldSwitch).GetMethod("HideDressingOnly",
    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
m?.Invoke(sw, null);
var dress = GameObject.Find("Dressing");
int on = 0, off = 0;
if (dress != null)
    foreach (var r in dress.GetComponentsInChildren<Renderer>(true))
        if (r.enabled) on++; else off++;
return "invoked hide; Dressing renderersOn=" + on + " off=" + off + " real=" + Cypher.Systems.CampusWorldSwitch.RealCampusActive;
