// CS423 —— 碰撞体检：玩家是否有 CharacterController、结构件缺不缺 Collider
// 菜单 Tools/CS423/碰撞体检
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DiagCollision
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_diag_collision";
    static double deadline;

    static DiagCollision()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/碰撞体检")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 碰撞体检失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 碰撞体检出错: " + e); }
    }

    static void Run()
    {
        // 1) 玩家 rig
        var rigs = UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include);
        Debug.Log("[CS423] XROrigin 数量 " + rigs.Length);
        foreach (var rig in rigs)
        {
            var cc = rig.GetComponent<CharacterController>();
            var cap = rig.GetComponent<CapsuleCollider>();
            var rb = rig.GetComponent<Rigidbody>();
            Debug.Log("[CS423] rig '" + rig.name + "' CharacterController=" + (cc != null ? "有" : "无") +
                      " Capsule=" + (cap != null ? "有" : "无") +
                      " Rigidbody=" + (rb != null ? "有" : "无"));
            if (cc != null)
            {
                Debug.Log("[CS423] CC center=" + cc.center + " height=" + cc.height + " radius=" + cc.radius +
                          " enabled=" + cc.enabled + " slopeLimit=" + cc.slopeLimit);
            }
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
            {
                var c = t.GetComponent<CharacterController>();
                if (c != null && c.gameObject != rig.gameObject)
                    Debug.Log("[CS423] 子物体上的 CC: " + t.name + " enabled=" + c.enabled);
            }
        }

        // 2) 结构件有没有 Collider
        var missing = new Dictionary<string, int>();
        var root = GameObject.Find("Store");
        if (root != null)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (!(n.StartsWith("SM_Shelf") || n.StartsWith("SM_Fridge") || n.StartsWith("SM_Promo")
                      || n.StartsWith("SM_Floor") || n.StartsWith("SM_Ceiling") || n.StartsWith("SM_Wall")
                      || n.StartsWith("SM_LightPanel") || n.StartsWith("SM_Door") || n.StartsWith("SM_Basket")))
                    continue;
                var cols = t.GetComponents<Collider>();
                if (cols.Length == 0)
                {
                    string prefix = n.Split('_')[1];
                    if (!missing.ContainsKey(prefix)) missing[prefix] = 0;
                    missing[prefix]++;
                }
            }
        }
        foreach (var kv in missing)
            Debug.LogWarning("[CS423] 缺 Collider: " + kv.Key + " 类共 " + kv.Value + " 件");

        // 3) 全场碰撞体统计
        int boxes = 0, others = 0;
        foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
        {
            if (c is BoxCollider) boxes++; else others++;
        }
        Debug.Log("[CS423] Collider 合计 BoxCollider=" + boxes + " 其他=" + others);

        // 4) 层碰撞矩阵有没有全开
        Debug.Log("[CS423] Layer10 与 Default 碰撞=" + !Physics.GetIgnoreLayerCollision(10, 0) +
                  " / Layer9 与 Default=" + !Physics.GetIgnoreLayerCollision(9, 0));

        Debug.Log("[CS423] 碰撞体检完成");
    }
}
