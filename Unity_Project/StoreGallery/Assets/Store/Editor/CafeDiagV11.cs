// 一次性：查便利店灯开关的挂载方式、位置、朝向、外观件（v11 diag）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeDiagV11
{
    const string Marker = "Assets/Store/.cafe_diag_v11";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Report = @"D:\CS423期末项目资源\06_Preview\cafe_diag_v11.txt";

    static CafeDiagV11() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;

        var sb = new StringBuilder();
        var switches = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(mb => mb != null && mb.GetType().Name == "LightSwitch").ToList();
        sb.AppendLine("LightSwitch 组件数: " + switches.Count);
        foreach (var sw in switches)
        {
            var go = sw.gameObject;
            var t = go.transform;
            var chain = new StringBuilder();
            var p = t;
            int g = 0;
            while (p != null && g++ < 8) { chain.Insert(0, p.name + "/"); p = p.parent; }
            sb.AppendLine($"\n[{go.name}] 路径={chain} active={go.activeInHierarchy}");
            sb.AppendLine($"  pos={t.position} rot={t.eulerAngles} scale={t.lossyScale}");
            var so = new SerializedObject(sw);
            var lp = so.FindProperty("lights");
            sb.AppendLine($"  lights={(lp != null ? lp.arraySize : -1)} affectAmbient={(so.FindProperty("affectAmbient")?.boolValue)} startOn={(so.FindProperty("startOn")?.boolValue)}");
            var comps = go.GetComponents<Component>().Select(c => c == null ? "null" : c.GetType().Name);
            sb.AppendLine("  组件: " + string.Join(", ", comps));
            sb.AppendLine("  层级:");
            Dump(t, 1, sb);
        }

        File.WriteAllText(Report, sb.ToString());
        File.WriteAllText(Marker, "v11");
        Debug.Log("[CAFE-DIAG11] " + Report);
    }

    static void Dump(Transform t, int depth, StringBuilder sb)
    {
        string pad = new string(' ', depth * 2);
        var r = t.GetComponent<Renderer>();
        string b = "";
        if (r != null)
        {
            var bb = r.bounds;
            b = $" bounds x {bb.min.x:F2}..{bb.max.x:F2} y {bb.min.y:F2}..{bb.max.y:F2} z {bb.min.z:F2}..{bb.max.z:F2} 材质={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}";
        }
        sb.AppendLine($"{pad}{t.name} pos={t.position}{b}");
        foreach (Transform c in t) Dump(c, depth + 1, sb);
    }
}
