// 一次性诊断：摸清 Store.unity 里街道/墙面/店面的世界范围，供咖啡店定位
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafePlaceDiag
{
    const string Marker = "Assets/Store/.cafe_place_diag_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Report = @"D:\CS423期末项目资源\06_Preview\cafe_place_diag.txt";

    static CafePlaceDiag() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("[CAFE-DIAG] 非 Store 场景: " + SceneManager.GetActiveScene().path); return; }

        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine("场景: " + scene.path);

        sb.AppendLine("\n== 场景根对象 ==");
        foreach (var go in scene.GetRootGameObjects()) sb.AppendLine("  " + go.name + (go.activeSelf ? "" : " [未激活]"));

        string[] keys = { "selfwall", "block", "facade", "street", "floor", "ground", "wall", "door", "awn", "sign", "counter" };
        sb.AppendLine("\n== 关键渲染器世界包围盒 (含未激活) ==");
        var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        sb.AppendLine($"  渲染器总数: {rends.Length}");
        foreach (var r in rends.OrderBy(x => x.bounds.min.x))
        {
            var n = r.name.ToLower();
            if (!keys.Any(k => n.Contains(k))) continue;
            var t = r.transform;
            var chain = new StringBuilder();
            int guard = 0;
            while (t != null && guard++ < 6) { chain.Insert(0, t.name + "/"); t = t.parent; }
            var b = r.bounds;
            sb.AppendLine($"  {r.name,-34} min=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2}) max=({b.max.x:F2},{b.max.y:F2},{b.max.z:F2})  路径={chain}{(r.gameObject.activeInHierarchy ? "" : " [未激活]")}");
        }

        sb.AppendLine("\n== 全部渲染器 X 区间统计 ==");
        if (rends.Length > 0)
        {
            sb.AppendLine($"  X: {rends.Min(r => r.bounds.min.x):F2} .. {rends.Max(r => r.bounds.max.x):F2}");
            sb.AppendLine($"  Y: {rends.Min(r => r.bounds.min.y):F2} .. {rends.Max(r => r.bounds.max.y):F2}");
            sb.AppendLine($"  Z: {rends.Min(r => r.bounds.min.z):F2} .. {rends.Max(r => r.bounds.max.z):F2}");
        }

        sb.AppendLine("\n== 名字含 Cafe 的对象（若已存在） ==");
        foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (tr.name.ToLower().Contains("cafe")) sb.AppendLine("  " + tr.name);

        File.WriteAllText(Report, sb.ToString());
        File.WriteAllText(Marker, "v1");
        Debug.Log("[CAFE-DIAG] 已写入 " + Report);
    }
}
