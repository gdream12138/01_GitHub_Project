// 一次性：核对交互链生成物（热区数量/杯子位置/门/座位/状态机引用）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeCheck
{
    const string Marker = "Assets/Store/.cafe_check_v1";
    const string Report = @"D:\CS423期末项目资源\06_Preview\cafe_check.txt";

    static CafeCheck() { EditorApplication.delayCall += TryRun; }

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
        var sys = root.GetComponent<CafeOrderSystem>();
        sb.AppendLine("CafeOrderSystem=" + (sys != null));
        if (sys != null)
            sb.AppendLine($"  header={(sys.header != null)} rows={(sys.rows != null ? sys.rows.Length : 0)} footer={(sys.footer != null)} cup={(sys.cup != null)} cupActive={(sys.cup != null && sys.cup.activeSelf)} seats={(sys.seatEyes != null ? sys.seatEyes.Length : 0)}");

        var hots = root.GetComponentsInChildren<CafeHotspot>(true);
        sb.AppendLine("hotspots=" + hots.Length);
        foreach (var h in hots)
            sb.AppendLine($"  {h.name} kind={h.kind} idx={h.index} col={(h.GetComponent<Collider>() != null)}");

        var cup = GameObject.Find("CAFE_Cup");
        if (cup != null)
        {
            sb.AppendLine($"cup pos={cup.transform.position}");
            foreach (var r in cup.GetComponentsInChildren<Renderer>())
                sb.AppendLine($"  {r.name} bounds={r.bounds.min} .. {r.bounds.max} active={r.gameObject.activeInHierarchy}");
        }
        else sb.AppendLine("CAFE_Cup 缺失");

        sb.AppendLine("附近台面上的杯子类物件：");
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var b = r.bounds; var c = b.center;
            if (c.x < -6.75f || c.x > -6.45f) continue;
            if (c.z < 2.35f || c.z > 2.75f) continue;
            sb.AppendLine($"  {r.name} c={c} size={b.size} mat={r.sharedMaterial?.name}");
        }

        var door = GameObject.Find("CAFE_Door")?.GetComponent<CafeDoor>();
        if (door != null)
        {
            sb.AppendLine($"door leafL={(door.leafL != null)} leafR={(door.leafR != null)}");
            if (door.leafL != null) sb.AppendLine($"  L pos={door.leafL.position} rot={door.leafL.eulerAngles}");
            if (door.leafR != null) sb.AppendLine($"  R pos={door.leafR.position} rot={door.leafR.eulerAngles}");
        }
        else sb.AppendLine("CAFE_Door 缺失");

        var seats = root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("CAFE_SeatEye"));
        foreach (var s in seats) sb.AppendLine($"{s.name} pos={s.position} fwd={s.forward}");

        File.WriteAllText(Report, sb.ToString());
    }
}
