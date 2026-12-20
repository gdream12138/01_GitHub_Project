// 一次性：取便利店墙面漆实际颜色，作为咖啡店外墙基准（v21 诊断）
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CafeMatProbe
{
    const string Marker = "Assets/Store/.cafe_mat_probe";
    const string Report = @"D:\CS423期末项目资源\06_Preview\cafe_mat_probe.txt";

    static CafeMatProbe() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        var sb = new StringBuilder();
        foreach (var p in new[] { "Assets/Store/Materials/M_Wall_Paint.mat", "Assets/Store/Materials/M_Block_Wall.mat" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { sb.AppendLine("[缺] " + p); continue; }
            sb.AppendLine($"{p}: base={m.GetColor("_BaseColor")} smooth={m.GetFloat("_Smoothness")} met={m.GetFloat("_Metallic")} shader={m.shader.name}");
        }
        File.WriteAllText(Report, sb.ToString());
        File.WriteAllText(Marker, "v1");
        Debug.Log("[CAFE-PROBE] " + Report);
    }
}
