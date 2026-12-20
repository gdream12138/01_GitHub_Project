// CS423 便利店 —— 口香糖盒可抓取（v2）
// 关键修正：口香糖盒是 FBX 预制体实例的子对象，直接加组件存不住（保存后会被冲掉）。
// 所以先把柜台组 unpack 成普通对象，再补碰撞体 + 刚体 + 抓取组件。
// 碰撞体做了放大：横向 1.35 倍、纵深 2.5 倍（深度方向变大只影响命中率，看不出体积变大），
// 这样 5 cm 的小盒也能被手柄射线轻松扫到。
// 菜单 Tools/CS423/口香糖可抓取
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class GumGrabSetup
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_gum_grab";
    const string RootName = "Store_Counter_Set";
    const string Prefix = "PROP_GUM_";
    const int NameLength = 11;   // PROP_GUM_01

    static int attempts;

    static GumGrabSetup()
    {
        EditorApplication.delayCall += TryRun;
    }

    [MenuItem("Tools/CS423/口香糖可抓取")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 口香糖可抓取失败: " + e); }
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Retry(); return; }
        if (SceneManager.GetActiveScene().path != ScenePath) { Retry(); return; }
        if (GameObject.Find("PROP_GUM_01") == null) { Retry(); return; }

        try
        {
            Run();
            File.WriteAllText(Marker, "v2");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 口香糖可抓取出错: " + e);
        }
    }

    static void Retry()
    {
        if (++attempts > 600) return;
        EditorApplication.delayCall += TryRun;
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();

        // 1) 先把 FBX 实例拆成普通对象，否则新加的组件保存不下来
        var root = GameObject.Find(RootName);
        if (root != null && PrefabUtility.IsPartOfPrefabInstance(root))
        {
            var outer = PrefabUtility.GetOutermostPrefabInstanceRoot(root);
            PrefabUtility.UnpackPrefabInstance(outer, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Debug.Log("[CS423] 柜台组已 unpack 成普通对象：" + outer.name);
        }

        // 2) 给 15 盒补组件
        int count = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name.Length != NameLength || !t.name.StartsWith(Prefix)) continue;

            var go = t.gameObject;

            var rends = go.GetComponentsInChildren<Renderer>();
            Vector3 size = new Vector3(0.019f, 0.052f, 0.054f);   // 建模尺寸兜底
            Vector3 center = Vector3.zero;
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                size = t.InverseTransformVector(b.size);
                center = t.InverseTransformPoint(b.center);
            }

            var box = go.GetComponent<BoxCollider>();
            if (box == null) box = go.AddComponent<BoxCollider>();
            box.center = center;
            // 横向放大 1.35 倍便于瞄；纵深放大 2.5 倍，斜着看也能打到（视觉上看不出变大）
            box.size = new Vector3(Mathf.Max(size.x * 2.5f, 0.050f),
                                   Mathf.Max(size.y * 1.35f, 0.068f),
                                   Mathf.Max(size.z * 1.35f, 0.072f));

            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.mass = 0.05f;

            var grab = go.GetComponent<XRGrabInteractable>();
            if (grab == null) grab = go.AddComponent<XRGrabInteractable>();
            grab.throwOnDetach = false;

            go.layer = 0;   // Default：手柄射线能打到
            count++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 口香糖可抓取配置完成，共 " + count + " 盒（已 unpack，组件可持久保存）");
    }
}
