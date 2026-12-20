// 一次性诊断：咖啡店可交互件的位置 + 玩家 rig 结构（给交互链定位用）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CafeDiagV21
{
    const string Marker = "Assets/Store/.cafe_diag_v21";
    const string Report = @"D:\CS423期末项目资源\06_Preview\cafe_diag_v21.txt";

    static CafeDiagV21() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        try { Run(); File.WriteAllText(Marker, "v21"); }
        catch (System.Exception e) { File.WriteAllText(Report, e.ToString()); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");
        if (root == null) { sb.AppendLine("CAFE_Root 缺失"); File.WriteAllText(Report, sb.ToString()); return; }

        string[] keys = { "OrderScreen", "Register", "POS", "Counter", "Stool", "Chair", "Table", "Door", "Cup", "Pickup", "Tray", "Sign", "Switch", "Cake", "Display", "Menu" };
        var rends = root.GetComponentsInChildren<Renderer>(true);
        sb.AppendLine("== 关键件（按名字过滤） ==");
        foreach (var r in rends.OrderBy(x => x.name))
        {
            if (!keys.Any(k => r.name.Contains(k))) continue;
            var b = r.bounds;
            sb.AppendLine($"{r.name,-34} min({b.min.x:0.000},{b.min.y:0.000},{b.min.z:0.000}) max({b.max.x:0.000},{b.max.y:0.000},{b.max.z:0.000})  col={(r.GetComponent<Collider>() != null ? "Y" : "-")} mat={r.sharedMaterial?.name}");
        }

        sb.AppendLine();
        sb.AppendLine("== 桌/椅 主干（按中心靠近判断） ==");
        foreach (var r in rends)
        {
            var b = r.bounds; var c = b.center;
            if (b.size.x > 1.2f || b.size.z > 1.8f) continue;
            if (c.y > 1.0f || c.y < 0.2f) continue;
            if (b.size.y < 0.05f) continue;
            sb.AppendLine($"{r.name,-34} c({c.x:0.00},{c.y:0.00},{c.z:0.00}) size({b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00})");
        }

        sb.AppendLine();
        sb.AppendLine("== 玩家 rig ==");
        foreach (var cc in Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
        {
            var t = cc.transform;
            sb.AppendLine($"CharacterController on {t.name} pos({t.position.x:0.00},{t.position.y:0.00},{t.position.z:0.00}) enabled={cc.enabled}");
        }
        foreach (var cam in Camera.allCameras)
            sb.AppendLine($"Camera {cam.name} pos({cam.transform.position.x:0.00},{cam.transform.position.y:0.00},{cam.transform.position.z:0.00}) fov={cam.fieldOfView:0} tag={cam.tag}");
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            sb.AppendLine($"Camera(any) {cam.name} active={cam.gameObject.activeInHierarchy} pos({cam.transform.position.x:0.00},{cam.transform.position.y:0.00},{cam.transform.position.z:0.00})");
        foreach (var go in Object.FindObjectsByType<Behaviour>(FindObjectsSortMode.None).Select(b => b.gameObject).Distinct())
        {
            var kw = go.GetComponent("KeyboardWalk");
            if (kw != null) sb.AppendLine($"KeyboardWalk on {go.name} parent={go.transform.parent?.name}");
        }

        sb.AppendLine();
        sb.AppendLine("== CAFE_Root 下已有的交互/脚本 ==");
        foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            sb.AppendLine($"{mb.GetType().Name} on {mb.name}");

        File.WriteAllText(Report, sb.ToString());
    }
}
