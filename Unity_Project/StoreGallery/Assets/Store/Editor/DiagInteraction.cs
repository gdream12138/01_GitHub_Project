// CS423 —— 交互体检（只打印，不改场景）
// 核对：商品所在层、可抓取组件的交互层、手柄射线 mask、相机 cullingMask
// 菜单 Tools/CS423/交互体检
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DiagInteraction
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_diag";
    static double deadline;

    static DiagInteraction()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/交互体检")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 体检失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;

        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 体检出错: " + e); }
    }

    static void Run()
    {
        // 1) 商品层与可抓取组件
        var store = GameObject.Find("Store");
        int sampled = 0, withGrab = 0;
        if (store != null)
        {
            foreach (var t in store.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("PROP_")) continue;
                if (sampled >= 3) break;
                bool grab = false;
                foreach (var c in t.GetComponents<Component>())
                {
                    var n = c.GetType().Name;
                    if (n.Contains("GrabInteractable"))
                    {
                        grab = true;
                        object layers = GetProp(c, "interactionLayers");
                        Debug.Log("[CS423] 例子 " + t.name + " layer=" + t.gameObject.layer +
                                  " 交互层=" + Describe(layers) +
                                  " 可抓取=" + (GetProp(c, "enabled") ?? "?"));
                    }
                }
                if (grab) withGrab++;
                else Debug.LogWarning("[CS423] " + t.name + " 上没有抓取组件");
                sampled++;
            }
        }

        // 2) 所有交互器
        int n2 = 0;
        foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            var tn = mb.GetType().Name;
            if (!tn.Contains("Interactor")) continue;
            object ray = GetProp(mb, "raycastMask");
            object tel = GetProp(mb, "teleportLayerMask");
            object il = GetProp(mb, "interactionLayers");
            Debug.Log("[CS423] 交互器 " + tn + " @ " + mb.name +
                      " raycastMask=" + Describe(ray) +
                      " teleportMask=" + Describe(tel) +
                      " 交互层=" + Describe(il));
            n2++;
        }
        Debug.Log("[CS423] 交互器总数 " + n2);

        // 3) 相机
        foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            Debug.Log("[CS423] 相机 " + cam.name + " cullingMask=" + cam.cullingMask + " clear=" + cam.clearFlags);

        // 4) 层名对照
        Debug.Log("[CS423] layer 9 name=" + LayerMask.LayerToName(9) + " / layer 10 name=" + LayerMask.LayerToName(10));
        Debug.Log("[CS423] 交互体检完成");
    }

    static object GetProp(object o, string name)
    {
        var p = o.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (p != null) return p.GetValue(o);
        var f = o.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
        return f != null ? f.GetValue(o) : null;
    }

    static string Describe(object v)
    {
        if (v == null) return "无";
        if (v is LayerMask lm) return lm.value.ToString();
        var t = v.GetType();
        var val = t.GetProperty("value", BindingFlags.Public | BindingFlags.Instance);
        if (val != null) return val.GetValue(v).ToString();
        return v.ToString();
    }
}
