// CS423 融合工程 —— 给两个场景的 rig 挂上点按抓取（一次性）
// GrabToggle 挂在 rig 根上，靠 rig 里的 XRRayInteractor 工作：
//   G 按一下把准星指着的物体抓在手上，再按一下放下
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[InitializeOnLoad]
public static class UnifyInput2
{
    const string StorePath = "Assets/Store/Scenes/Store.unity";
    const string GalleryPath = "Assets/Gallery/Scenes/SampleScene.unity";
    const string MarkerRel = "Assets/Store/.unify_input2";
    const string ReportPath = @"D:\CS423期末项目资源\06_Preview\unify_input2.txt";

    static double deadline;
    static bool started;

    static UnifyInput2()
    {
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel))) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (started) return;
        // Play 模式下不能切换场景文件，保持等待（每次顺延超时）
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            deadline = EditorApplication.timeSinceStartup + 300.0;
            return;
        }
        if (EditorApplication.timeSinceStartup > deadline) { EditorApplication.update -= Poll; Debug.Log("[CS423] UnifyInput2 超时"); return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        started = true;
        EditorApplication.update -= Poll;
        try { Run(); }
        catch (Exception e) { Debug.LogError("[CS423] UnifyInput2 异常: " + e); }
    }

    [MenuItem("Tools/CS423/挂载点按抓取")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== 挂载点按抓取 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        DoScene(StorePath, "便利店", sb);
        DoScene(GalleryPath, "画廊", sb);
        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel), "done", Encoding.UTF8);
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[CS423] UnifyInput2 完成\n" + sb.ToString());
    }

    static void DoScene(string path, string label, StringBuilder sb)
    {
        sb.AppendLine("---- " + label);
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        GameObject rig = null;
        foreach (var go in scene.GetRootGameObjects())
            if (go.name.StartsWith("XR Origin")) { rig = go; break; }

        if (rig == null) { sb.AppendLine("  !! 未找到 rig"); return; }

        var gt = rig.GetComponent<GrabToggle>();
        if (gt == null) { gt = rig.AddComponent<GrabToggle>(); sb.AppendLine("  ++ 已挂 GrabToggle"); }
        else sb.AppendLine("  .. GrabToggle 已存在");
        gt.rig = rig.transform;
        gt.toggleKey = UnityEngine.InputSystem.Key.G;

        int rayCount = 0;
        foreach (var r in rig.GetComponentsInChildren<XRRayInteractor>(true)) rayCount++;
        sb.AppendLine("  rig 下 XRRayInteractor 数量 = " + rayCount);
        if (rayCount == 0) sb.AppendLine("  !! 没有射线交互器，点按抓取不会生效");

        EditorSceneManager.MarkSceneDirty(scene);
        sb.AppendLine("  保存 = " + EditorSceneManager.SaveScene(scene));
    }
}
