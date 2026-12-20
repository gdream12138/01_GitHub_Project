// CS423 —— 给店内结构件补碰撞
// 体检发现：货架 3 件、冷柜 4 件、促销台、篮筐堆都没有 Collider，玩家会直接走进货架和冰柜里。
// 只给"该挡人的大件"加 BoxCollider，地垫/灯盘/天花板/门框这类不用加。
// 菜单 Tools/CS423/补结构件碰撞
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StructureColliders
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_struct_col";
    static double deadline;

    // 只需要这几种挡人（前缀）
    static readonly string[] SolidPrefixes =
    {
        "SM_Shelf",
        "SM_Fridge_Body",
        "SM_Promo",
        "SM_Basket_Stack",
        "SM_DoorFrame",
    };

    static StructureColliders()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/补结构件碰撞")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 补碰撞失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 补碰撞出错: " + e); }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        var store = GameObject.Find("Store");
        if (store == null) { Debug.LogError("[CS423] 找不到 Store"); return; }

        int added = 0;
        foreach (var t in store.GetComponentsInChildren<Transform>(true))
        {
            bool match = false;
            foreach (var p in SolidPrefixes)
                if (t.name.StartsWith(p)) { match = true; break; }
            if (!match) continue;

            if (t.GetComponent<Collider>() != null) continue;

            var rend = t.GetComponent<Renderer>();
            if (rend == null) continue;

            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = rend.localBounds.center;
            box.size = rend.localBounds.size;
            added++;
            Debug.Log("[CS423] 加碰撞 " + t.name + " size=" + box.size);
        }
        Debug.Log("[CS423] 结构件补碰撞完成，共 " + added + " 个");

        // 玩家 CharacterController 半径放大一点，避免贴墙时头穿进去
        var rigs = UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include);
        foreach (var r in rigs)
        {
            var cc = r.GetComponent<CharacterController>();
            if (cc == null) continue;
            if (cc.radius < 0.375f) cc.radius = 0.375f;
            if (cc.height < 1.7f) cc.height = 1.7f;
            cc.center = new Vector3(cc.center.x, cc.height * 0.5f, cc.center.z);
            Debug.Log("[CS423] CharacterController radius=" + cc.radius + " height=" + cc.height);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 碰撞收尾完成");
    }
}
