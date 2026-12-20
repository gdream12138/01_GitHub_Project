// CS423 融合工程 —— 传送门落点勘察（一次性）
// 导出两个场景里与"对面街 / 画廊预留门面 / 门 / 空气墙"相关的对象世界坐标与包围盒，
// 用于确定传送门两侧的确切位置。
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PortalSurvey
{
    const string StorePath = "Assets/Store/Scenes/Store.unity";
    const string GalleryPath = "Assets/Gallery/Scenes/SampleScene.unity";
    const string MarkerRel = "Assets/Store/.portal_survey";
    const string ReportPath = @"D:\CS423期末项目资源\06_Preview\portal_survey.txt";

    static double deadline;
    static bool started;

    static PortalSurvey()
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
        if (EditorApplication.timeSinceStartup > deadline) { EditorApplication.update -= Poll; Debug.Log("[CS423] PortalSurvey 超时"); return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        started = true;
        EditorApplication.update -= Poll;
        try { Run(); }
        catch (Exception e) { Debug.LogError("[CS423] PortalSurvey 异常: " + e); }
    }

    [MenuItem("Tools/CS423/传送门落点勘察")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== 传送门落点勘察 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        Dump(StorePath, "便利店 Store", sb);
        Dump(GalleryPath, "画廊 SampleScene", sb);
        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel), "done", Encoding.UTF8);
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[CS423] PortalSurvey 完成，见 " + ReportPath);
    }

    static readonly string[] Keys = { "Gallery", "Opp", "Shop", "Portal", "AirWall", "Door", "门", "预留" };

    static void Dump(string path, string label, StringBuilder sb)
    {
        sb.AppendLine("---- " + label + " : " + path);
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        var roots = scene.GetRootGameObjects();
        sb.AppendLine("根对象 " + roots.Length + " 个：");
        foreach (var r in roots)
        {
            var b = Bounds(r);
            sb.AppendLine(string.Format("  [根] {0}  pos={1}  size={2}",
                r.name, r.transform.position.ToString("F2"),
                b.HasValue ? b.Value.size.ToString("F2") : "-"));
        }

        sb.AppendLine("关键对象（含关键字）：");
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            bool hit = false;
            foreach (var k in Keys) { if (t.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { hit = true; break; } }
            if (!hit) continue;

            var b = Bounds(t.gameObject);
            sb.AppendLine(string.Format("    {0}  pos={1}  {2}",
                t.name, t.position.ToString("F2"),
                b.HasValue ? ("bounds.center=" + b.Value.center.ToString("F2") + " size=" + b.Value.size.ToString("F2")) : "无渲染体"));
        }

        // 全场渲染包围盒
        bool hasAll = false; Bounds all = new Bounds();
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!hasAll) { all = r.bounds; hasAll = true; } else all.Encapsulate(r.bounds);
        }
        if (hasAll) sb.AppendLine("全场包围盒 center=" + all.center.ToString("F2") + " size=" + all.size.ToString("F2"));
        sb.AppendLine();
    }

    static Bounds? Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs == null || rs.Length == 0) return null;
        bool has = false; Bounds b = new Bounds();
        foreach (var r in rs)
        {
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }
}
