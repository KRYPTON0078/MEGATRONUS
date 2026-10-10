var path = "Assets/_Project/Art/Characters/Krypton/MetaHuman/Krypton_MH.fbx";
var imp = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(path);
var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
var inst = (GameObject)UnityEngine.Object.Instantiate(go);
inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
var all = inst.GetComponentsInChildren<Transform>(true);
var byName = new System.Collections.Generic.Dictionary<string, Transform>();
foreach (var t in all) if (!byName.ContainsKey(t.name)) byName[t.name] = t;
foreach (var b in imp.humanDescription.skeleton)
    if (byName.ContainsKey(b.name)) byName[b.name].localRotation = b.rotation;
string s = "thighL=" + byName["thigh_l"].position.ToString("F2") + " thighR=" + byName["thigh_r"].position.ToString("F2");
s += " armL dir=" + (byName["lowerarm_l"].position - byName["upperarm_l"].position).normalized.ToString("F2");
s += " armR dir=" + (byName["lowerarm_r"].position - byName["upperarm_r"].position).normalized.ToString("F2");
s += " eyeL=" + byName["FACIAL_L_Eye"].position.ToString("F2");
UnityEngine.Object.DestroyImmediate(inst);
return s;
