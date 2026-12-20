using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// CS423 融合工程 —— 传送门收尾（一次性）
// 1) 关掉两侧 PortalDoor 的秒级调试日志，避免演示时 Console 刷屏
// 2) 画廊默认出生点从门外 (2.91,-1.41,-4.20) 移到门内，
//    否则在 SampleScene 里直接 Play 时，往前一步就会踩进返回门
[InitializeOnLoad]
public static class PortalFinalize
{
    const string StoreScene = "Assets/Store/Scenes/Store.unity";
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.portal_finalize";
    const string Report = @"D:\CS423期末项目资源\06_Preview\portal_finalize.txt";

    static readonly StringBuilder log = new StringBuilder();

    static PortalFinalize()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.update -= Tick;
            EditorApplication.delayCall += () => EditorApplication.update += Tick;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.timeSinceStartup < 8.0) return;

        EditorApplication.update -= Tick;
        try { Run(); }
        catch (Exception e)
        {
            log.AppendLine("异常: " + e);
            File.WriteAllText(Report, log.ToString());
            Debug.LogError("[CS423] PortalFinalize 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 传送门收尾 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");

        var store = EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);
        foreach (var d in UnityEngine.Object.FindObjectsByType<PortalDoor>(FindObjectsInactive.Include))
        {
            d.debugLog = false;
            log.AppendLine("Store: " + d.name + " debugLog=false 目标=" + d.targetScene);
        }
        EditorSceneManager.MarkSceneDirty(store);
        EditorSceneManager.SaveScene(store);

        var gal = EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);
        foreach (var d in UnityEngine.Object.FindObjectsByType<PortalDoor>(FindObjectsInactive.Include))
        {
            d.debugLog = false;
            log.AppendLine("Gallery: " + d.name + " debugLog=false 目标=" + d.targetScene);
        }

        var kw = UnityEngine.Object.FindAnyObjectByType<KeyboardWalk>();
        if (kw != null)
        {
            var t = kw.transform;
            log.AppendLine("画廊出生点（改前） " + t.position.ToString("F2"));
            var cc = t.GetComponent<CharacterController>();
            if (cc == null) cc = t.GetComponentInChildren<CharacterController>();
            if (cc != null) cc.enabled = false;
            t.position = new Vector3(0.50f, -1.44f, -0.60f);
            t.rotation = Quaternion.Euler(0f, 0f, 0f);
            if (cc != null) cc.enabled = true;
            log.AppendLine("画廊出生点（改后） " + t.position.ToString("F2") + " 朝向 +Z 进厅");
        }
        else log.AppendLine("画廊: 找不到 KeyboardWalk/rig");

        EditorSceneManager.MarkSceneDirty(gal);
        EditorSceneManager.SaveScene(gal);

        EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 传送门收尾完成，见 " + Report);
    }
}
