// 一次性：排查门洞前遮挡物与玻璃材质状态（v6）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeDiagV6
{
    const string Marker = "Assets/Store/.cafe_diag_v6";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Report = @"D:\CS423期末项目资源\06_Preview\cafe_diag_v6.txt";

    static CafeDiagV6() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;

        var sb = new StringBuilder();
        // 相机 (-7.05,1.6,-6.2) 朝 +Z，视野 x -9..-5.2，y 0.2..3.0
        var region = new Bounds(new Vector3(-7.05f, 1.6f, -3.55f), new Vector3(4.2f, 3.2f, 1.6f));
        sb.AppendLine("== 与门洞前区域相交的渲染器（按 z 从小到大=近到远）==");
        var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(r => r.bounds.Intersects(region)).OrderBy(r => r.bounds.min.z);
        foreach (var r in rends)
        {
            var b = r.bounds;
            sb.AppendLine($"  {r.name,-32} z {b.min.z:F2}..{b.max.z:F2}  x {b.min.x:F2}..{b.max.x:F2}  y {b.min.y:F2}..{b.max.y:F2}  材质={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}  父={(r.transform.parent != null ? r.transform.parent.name : "-")}");
        }

        sb.AppendLine("\n== 所有玻璃材质渲染器 ==");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                 .Where(r => r.sharedMaterial != null && (r.sharedMaterial.name.Contains("Glass"))).OrderBy(r => r.name))
        {
            var b = r.bounds;
            sb.AppendLine($"  {r.name,-30} x {b.min.x:F2}..{b.max.x:F2} y {b.min.y:F2}..{b.max.y:F2} z {b.min.z:F2}..{b.max.z:F2} 材质={r.sharedMaterial.name}");
        }

        sb.AppendLine("\n== 玻璃材质属性 ==");
        foreach (var p in new[] { "M_Cafe_Glass", "M_Cafe_WinGlass", "M_Cafe_CaseGlass" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/Cafe/" + p + ".mat");
            if (m == null) { sb.AppendLine("  [缺] " + p); continue; }
            sb.AppendLine($"  {p}: shader={m.shader.name} surface={m.GetFloat("_Surface")} zwrite={m.GetFloat("_ZWrite")} blend={m.GetFloat("_Blend")} queue={m.renderQueue} base={m.GetColor("_BaseColor")} kw={string.Join(",", m.shaderKeywords)}");
        }

        sb.AppendLine("\n== 招牌相关 ==");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                 .Where(r => r.name.Contains("Cafe_Sign")))
        {
            var b = r.bounds;
            sb.AppendLine($"  {r.name,-26} x {b.min.x:F2}..{b.max.x:F2} y {b.min.y:F2}..{b.max.y:F2} z {b.min.z:F2}..{b.max.z:F2} 材质={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}");
        }
        var signMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/Cafe/M_Cafe_Sign.mat");
        var logoMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/Cafe/M_Cafe_Logo.mat");
        if (signMat != null) sb.AppendLine($"  M_Cafe_Sign base={signMat.GetColor("_BaseColor")} emis={signMat.GetColor("_EmissionColor")} kw={string.Join(",", signMat.shaderKeywords)}");
        if (logoMat != null) sb.AppendLine($"  M_Cafe_Logo base={logoMat.GetColor("_BaseColor")}");

        File.WriteAllText(Report, sb.ToString());
        File.WriteAllText(Marker, "v6");
        Debug.Log("[CAFE-DIAG6] " + Report);
    }
}
