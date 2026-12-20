// CS423 —— 口香糖抓不到：先体检
// 打印每个盒的碰撞体尺寸/所在层/交互层，再从顾客站位向盒心发射射线看先撞到谁
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class GumAudit
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_gum_audit";
    static double deadline;

    static GumAudit()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/口香糖体检")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        Run();
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 口香糖体检出错: " + e); }
    }

    static void Run()
    {
        // 顾客站位（柜台 -x 侧）
        var eye = new Vector3(-1.55f, 1.30f, -1.62f);
        int n = 0;

        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name.Length != 11 || !t.name.StartsWith("PROP_GUM_")) continue;
            n++;
            if (n > 3 && n != 15) continue;   // 只看前 3 个 + 最后一个，别刷屏

            var go = t.gameObject;
            var col = go.GetComponent<Collider>();
            var grab = go.GetComponent<XRGrabInteractable>();
            var rb = go.GetComponent<Rigidbody>();

            var boxCol = col as BoxCollider;
            string colInfo = col == null ? "无碰撞体" :
                (col.GetType().Name
                 + (boxCol != null ? " size=" + boxCol.size.ToString("F3") + " center=" + boxCol.center.ToString("F3") : "")
                 + " trigger=" + col.isTrigger + " layer=" + col.gameObject.layer);
            string layers = "?";
            if (grab != null)
            {
                foreach (var fn in new[] { "m_InteractionLayers", "m_InteractionLayerMask" })
                {
                    var f = grab.GetType().GetField(fn, BindingFlags.NonPublic | BindingFlags.Instance);
                    if (f == null) continue;
                    var v = f.GetValue(grab);
                    layers = v == null ? "null" : v.ToString();
                    break;
                }
            }
            Debug.Log("[CS423] GUM " + go.name + " active=" + go.activeInHierarchy
                      + " col=" + colInfo
                      + " grab=" + (grab != null) + " rb=" + (rb != null ? "kinematic=" + rb.isKinematic : "无")
                      + " 交互层=" + layers + " pos=" + go.transform.position.ToString("F3"));

            if (col == null) continue;

            var target = col.bounds.center;
            var dir = target - eye;
            float dist = dir.magnitude;
            dir.Normalize();

            // 模拟手柄射线：从顾客站位打到盒心，看第一个命中是谁
            int mask = ~(1 << 11);
            RaycastHit hit;
            if (Physics.Raycast(eye, dir, out hit, dist + 0.02f, mask))
            {
                Debug.Log("[CS423] GUM_HIT " + go.name + " 首个命中: " + hit.collider.gameObject.name
                          + " (layer " + hit.collider.gameObject.layer + ") 距离 " + hit.distance.ToString("F3")
                          + " / 目标距离 " + dist.ToString("F3"));
            }
            else
            {
                Debug.Log("[CS423] GUM_HIT " + go.name + " 射线什么都没打到");
            }
        }

        Debug.Log("[CS423] 口香糖体检完成，共 " + n + " 盒");
    }
}
// touch v2 2026-12-09
