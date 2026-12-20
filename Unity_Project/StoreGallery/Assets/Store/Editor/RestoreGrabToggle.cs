// CS423 融合工程 —— 复原：移除点按抓取组件（一次性）
// 把 GrabToggle 从两个场景的 rig 上摘掉，回到「XRI 原生按住抓取」的状态。
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class RestoreGrabToggle
{
    const string StorePath = "Assets/Store/Scenes/Store.unity";
    const string GalleryPath = "Assets/Gallery/Scenes/SampleScene.unity";
    const string MarkerRel = "Assets/Store/.restore_grab";
    const string ReportPath = @"D:\CS423期末项目资源\06_Preview\restore_grab.txt";

    static double deadline;
    static bool started;

    static RestoreGrabToggle()
    {
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel))) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (started) return;
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            deadline = EditorApplication.timeSinceStartup + 600.0;
            return;
        }
        if (EditorApplication.timeSinceStartup > deadline) { EditorApplication.update -= Poll; Debug.Log("[CS423] RestoreGrabToggle 超时"); return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        started = true;
        EditorApplication.update -= Poll;
        try { Run(); }
        catch (Exception e) { Debug.LogError("[CS423] RestoreGrabToggle 异常: " + e); }
    }

    [MenuItem("Tools/CS423/复原：移除点按抓取")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== 复原：移除点按抓取 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        DoScene(StorePath, "便利店", sb);
        DoScene(GalleryPath, "画廊", sb);
        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel), "done", Encoding.UTF8);
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[CS423] RestoreGrabToggle 完成\n" + sb.ToString());
    }

    static void DoScene(string path, string label, StringBuilder sb)
    {
        sb.AppendLine("---- " + label);
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        int removed = 0;

        foreach (var go in scene.GetRootGameObjects())
        {
            var comps = go.GetComponentsInChildren<GrabToggle>(true);
            foreach (var c in comps)
            {
                if (c == null) continue;
                UnityEngine.Object.DestroyImmediate(c);
                removed++;
            }
        }

        sb.AppendLine("  已移除 GrabToggle 数量 = " + removed);
        EditorSceneManager.MarkSceneDirty(scene);
        sb.AppendLine("  保存 = " + EditorSceneManager.SaveScene(scene));
    }
}
