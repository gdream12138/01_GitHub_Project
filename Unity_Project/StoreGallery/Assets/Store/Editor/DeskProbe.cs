// 一次性：读出机甲摆件与收银台桌面的精确尺寸，供放置死侍摆件用
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class DeskProbe
{
    const string Marker = "Assets/Store/.desk_probe_v1";
    const string Out = @"D:\CS423期末项目资源\06_Preview\desk_probe.txt";

    static DeskProbe()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        var sb = new StringBuilder();

        void Dump(string name)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (t.name == name) { go = t.gameObject; break; }
            }
            if (go == null) { sb.AppendLine(name + " -> 未找到"); return; }

            sb.AppendLine("=== " + name + " ===");
            sb.AppendLine("  activeSelf=" + go.activeSelf + "  layer=" + LayerMask.LayerToName(go.layer));
            sb.AppendLine("  worldPos=" + go.transform.position.ToString("F4"));
            sb.AppendLine("  localScale=" + go.transform.lossyScale.ToString("F4"));
            sb.AppendLine("  eulerAngles=" + go.transform.eulerAngles.ToString("F2"));

            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) { sb.AppendLine("  无 Renderer"); return; }
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            sb.AppendLine("  renderers=" + rs.Length);
            sb.AppendLine("  boundsCenter=" + b.center.ToString("F4"));
            sb.AppendLine("  boundsSize=" + b.size.ToString("F4"));
            sb.AppendLine("  boundsMin=" + b.min.ToString("F4") + "  max=" + b.max.ToString("F4"));

            var cols = go.GetComponentsInChildren<Collider>(true);
            sb.AppendLine("  colliders=" + cols.Length);
            foreach (var c in cols) sb.AppendLine("    " + c.GetType().Name + " " + c.name);
        }

        Dump("PROP_Mech_Ornament");
        Dump("Mech_Model");
        Dump("SM_Counter_Top");
        Dump("SM_Counter_Body");

        // 收银台面上还有哪些东西
        sb.AppendLine();
        sb.AppendLine("=== 收银台面附近的渲染物 ===");
        var top = GameObject.Find("SM_Counter_Top");
        if (top != null)
        {
            var tb = new Bounds();
            var trs = top.GetComponentsInChildren<Renderer>(true);
            if (trs.Length > 0) { tb = trs[0].bounds; foreach (var r in trs) tb.Encapsulate(r.bounds); }
            sb.AppendLine("  台面 bounds 中心 " + tb.center.ToString("F3") + " 尺寸 " + tb.size.ToString("F3"));
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var c = r.bounds.center;
                if (c.y > tb.max.y - 0.02f && c.y < tb.max.y + 0.6f &&
                    Mathf.Abs(c.x - tb.center.x) < tb.size.x * 0.6f &&
                    Mathf.Abs(c.z - tb.center.z) < tb.size.z * 0.6f)
                {
                    sb.AppendLine("  " + r.name + "  center=" + c.ToString("F3") + " size=" + r.bounds.size.ToString("F3"));
                }
            }
        }

        File.WriteAllText(Out, sb.ToString());
        File.WriteAllText(Marker, "1");
    }
}