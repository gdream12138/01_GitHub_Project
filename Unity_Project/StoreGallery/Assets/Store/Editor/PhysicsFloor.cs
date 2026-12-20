// CS423 —— 店内物理地板
// 体检：SM_Floor 只有 MeshFilter + MeshRenderer，没有任何 Collider。
// 之前靠射线传送，TeleportArea 那块 4cm 厚的盒子就是"落点"，所以一直没暴露。
// 一旦换成连续移动（DynamicMoveProvider + CharacterController），店里没有地方站，会直接掉下去。
//
// 做法：在 SM_Floor 下建一个不渲染的 PHY_Floor，BoxCollider 精确套住地板网格包围盒。
// 放 Solid(11) 层：射线掩码 ~(1<<11) 会跳过它，地板不会抢抓取/传送射线的第一次命中，但物理照常挡人。
// 菜单 Tools/CS423/建物理地板
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PhysicsFloor
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_physfloor";
    const int SolidLayer = 11;
    static double deadline;

    static PhysicsFloor()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/建物理地板")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 物理地板失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 物理地板出错: " + e); }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        var store = GameObject.Find("Store");
        if (store == null) { Debug.LogError("[CS423] 找不到 Store"); return; }

        Transform floor = null;
        foreach (var t in store.GetComponentsInChildren<Transform>(true))
            if (t.name == "SM_Floor") { floor = t; break; }
        if (floor == null) { Debug.LogError("[CS423] 找不到 SM_Floor"); return; }

        var rend = floor.GetComponent<Renderer>();
        if (rend == null) { Debug.LogError("[CS423] SM_Floor 没有 Renderer"); return; }

        // 清掉上一版（可重复跑）
        var old = floor.Find("PHY_Floor");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var b = rend.localBounds;

        var go = new GameObject("PHY_Floor");
        go.layer = SolidLayer;
        go.transform.SetParent(floor, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var box = go.AddComponent<BoxCollider>();
        box.center = b.center;
        box.size = b.size;

        Debug.Log("[CS423] PHY_Floor size=" + box.size.ToString("F3") + " center=" + box.center.ToString("F3") + " layer=" + go.layer + " 世界顶面 y=" + (rend.transform.TransformPoint(b.max)).y.ToString("F2"));

        // 落点快检：全层看地板在不在，再用射线掩码看会不会挡射线
        Vector2[] pts = { new Vector2(0.0f, 0.0f), new Vector2(2.5f, 2.0f), new Vector2(-2.5f, -2.5f), new Vector2(0.9f, -3.6f) };
        foreach (var p in pts)
        {
            var from = new Vector3(p.x, 1.4f, p.y);
            RaycastHit hAll, hMask;
            bool okAll = Physics.Raycast(from, Vector3.down, out hAll, 4f, ~0);
            bool okMask = Physics.Raycast(from, Vector3.down, out hMask, 4f, ~(1 << SolidLayer));
            string all = okAll ? (hAll.collider.name + " d=" + hAll.distance.ToString("F2")) : "无";
            string mask = okMask ? (hMask.collider.name + " d=" + hMask.distance.ToString("F2")) : "无";
            Debug.Log("[CS423] 落点 (" + p.x + "," + p.y + ") 全层命中: " + all + " | 射线命中: " + mask);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 物理地板收尾完成");
    }
}
