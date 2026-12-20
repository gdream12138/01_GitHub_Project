// 一次性：扫描前柜台占用情况 + 清理残留调试物件
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeCounterScan
{
    const string Marker = "Assets/Store/.cafe_scan_v1";
    const string Report = @"D:\CS423期末项目资源\06_Preview\cafe_scan.txt";

    static CafeCounterScan() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (SceneManager.GetActiveScene().path != "Assets/Store/Scenes/Store.unity") return;
        try { Run(); File.WriteAllText(Marker, "1"); }
        catch (System.Exception e) { File.WriteAllText(Report, e.ToString()); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");

        sb.AppendLine("== 前柜台占用（x 排序，中心在 y1.0~1.75、z2.2~2.9）==");
        var items = new System.Collections.Generic.List<(string n, float xmin, float xmax, float zmin, float zmax, float ymax)>();
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var b = r.bounds;
            if (b.center.y < 1.0f || b.center.y > 1.75f) continue;
            if (b.center.z < 2.2f || b.center.z > 2.9f) continue;
            if (b.size.x > 1.0f) continue;
            items.Add((r.name, b.min.x, b.max.x, b.min.z, b.max.z, b.max.y));
        }
        foreach (var it in items.OrderBy(i => i.xmin))
            sb.AppendLine($"{it.n,-34} x[{it.xmin:0.000},{it.xmax:0.000}] z[{it.zmin:0.000},{it.zmax:0.000}] ymax={it.ymax:0.000}");

        sb.AppendLine();
        sb.AppendLine("== 清理残留调试物 ==");
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string n = t.name;
            if (n.StartsWith("Probe") || n.StartsWith("TextProbe") || n.StartsWith("__") ||
                n.StartsWith("T_Row") || n.StartsWith("T_Header") || n.StartsWith("T_Footer") ||
                n == "ScreenPanel" || n == "BG" || n == "T")
            {
                sb.AppendLine("  删除 " + n + " @" + t.position);
                Object.DestroyImmediate(t.gameObject);
            }
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        File.WriteAllText(Report, sb.ToString());
    }
}
