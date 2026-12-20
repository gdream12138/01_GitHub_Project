// CS423 —— 门洞通行体检
// 玩家反馈"门开之后走出去就回不来"。这个脚本看门洞区域到底被谁挡住了：
//   1) 门框 / 门扇 的碰撞体世界包围盒
//   2) 门洞中心上下、内外各点做 OverlapBox，列出所有 Collider
// 只打印日志，不改场景。
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DiagExit
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_exit_diag";
    static double deadline;

    static DiagExit()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/门洞通行体检")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        Run();
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker))
        {
            EditorApplication.update -= Poll;
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;

        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 门洞体检出错: " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[CS423] ===== 门洞通行体检 v2 =====");

        // 玩家
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name.Contains("XR Origin") || t.name == "XROrigin")
                sb.AppendLine("[CS423] 玩家位置 " + t.position.ToString("F2"));
        }

        // 门扇 / 门框
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!(t.name.StartsWith("SM_FrontDoor_Swing") || t.name == "SM_DoorFrame"
                  || t.name == "SM_DoorMat" || t.name.StartsWith("SM_FridgeDoor"))) continue;

            var col = t.GetComponent<Collider>();
            sb.AppendLine("[CS423] " + t.name
                          + " pos=" + t.position.ToString("F2")
                          + " scale=" + t.lossyScale.ToString("F2")
                          + " collider=" + (col != null ? col.GetType().Name + " bounds=" + col.bounds.ToString("F3") : "无"));
        }

        // 门洞内外各点采样
        Vector3[] pts = {
            new Vector3(0.90f, 1.00f, -3.15f),   // 门洞正中
            new Vector3(0.90f, 1.00f, -2.60f),   // 门内 0.55 m
            new Vector3(0.90f, 1.00f, -3.70f),   // 门外 0.55 m
            new Vector3(0.35f, 1.00f, -3.15f),   // 门洞左
            new Vector3(1.45f, 1.00f, -3.15f),   // 门洞右
            new Vector3(0.90f, 0.30f, -3.15f),   // 门洞贴地
        };
        foreach (var p in pts)
        {
            var cols = Physics.OverlapBox(p, new Vector3(0.12f, 0.12f, 0.12f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            sb.AppendLine("[CS423] 采样 " + p.ToString("F2") + " 命中 " + cols.Length + " 个:");
            foreach (var c in cols)
                sb.AppendLine("        - " + c.name.Replace("\n", " ") + " [" + LayerMask.LayerToName(c.gameObject.layer) + "] " + c.GetType().Name);
        }

        sb.AppendLine("[CS423] ===== 体检结束 =====");
        Debug.Log(sb.ToString());
    }
}
