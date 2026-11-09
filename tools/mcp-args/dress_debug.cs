var sb = new System.Text.StringBuilder();
foreach (var name in new[] { "Campus_Day_Geo", "Campus_Night_Geo", "Campus_Day", "Campus_Night" })
{
    var go = GameObject.Find(name);
    sb.Append(name + "=" + (go == null ? "null" : "ok"));
    if (go != null)
    {
        var d = go.transform.Find("Dressing");
        sb.Append(d == null ? " dressing=null" : " dressing=active=" + d.gameObject.activeInHierarchy);
        if (d != null)
        {
            int on = 0, off = 0;
            foreach (var r in d.GetComponentsInChildren<Renderer>(true))
                if (r.enabled) on++; else off++;
            sb.Append(" renderersOn=" + on + " off=" + off);
        }
    }
    sb.Append(" | ");
}
var sw = UnityEngine.Object.FindAnyObjectByType<Cypher.Systems.CampusWorldSwitch>();
sb.Append(" switch=" + (sw != null) + " real=" + Cypher.Systems.CampusWorldSwitch.RealCampusActive);
sb.Append(" hideDress=" + (sw != null && sw.hideProceduralDressing));
var dress = GameObject.Find("Dressing");
sb.Append(" FindDressing=" + (dress != null ? dress.transform.root.name + "/" + dress.transform.parent?.name : "null"));
return sb.ToString();
