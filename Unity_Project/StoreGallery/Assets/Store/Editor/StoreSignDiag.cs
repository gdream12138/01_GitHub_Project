// 一次性诊断：Unity 里店面/招牌几何是否存在、灯开关写了哪些引用
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StoreSignDiag
{
    const string Marker = "Assets/Store/.sign_diag_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Report = @"D:\CS423期末项目资源\06_Preview\store_sign_diag.txt";

    static StoreSignDiag() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("[SIGN-DIAG] 非 Store 场景"); return; }

        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine("场景: " + scene.path);

        sb.AppendLine("\n== 名字匹配 Sign / Facade / Awning / Logo / Door 的渲然器 ==");
        var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var r in rends)
        {
            var n = r.name.ToLower();
            if (!(n.Contains("sign") || n.Contains("facade") || n.Contains("awning") || n.Contains("logo") || n.Contains("door"))) continue;
            var chain = new StringBuilder();
            var t = r.transform;
            int guard = 0;
            while (t != null && guard++ < 8) { chain.Insert(0, t.name + "/"); t = t.parent; }
            sb.AppendLine($"  {r.name,-26} 材质={(r.sharedMaterial != null ? r.sharedMaterial.name : "null"),-28} 路径={chain}");
        }

        sb.AppendLine("\n== 所有 LightSwitch ==");
        foreach (var ls in Object.FindObjectsByType<LightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            sb.AppendLine($"  {ls.name}: lights={ls.lights?.Length ?? 0} emissive={ls.emissive?.Length ?? 0} signs={ls.signs?.Length ?? 0} emissionPower={ls.emissionPower} ambientDim={ls.ambientDimFactor} affectAmbient={ls.affectAmbient}");
            if (ls.lights != null) sb.AppendLine("     lights: " + string.Join(", ", ls.lights.Where(x => x).Select(x => x.name)));
            if (ls.emissive != null) sb.AppendLine("     emissive: " + string.Join(", ", ls.emissive.Where(x => x).Select(x => x.name)));
            if (ls.signs != null) sb.AppendLine("     signs: " + string.Join(", ", ls.signs.Where(x => x).Select(x => x.name)));
        }

        sb.AppendLine("\n== 场景根对象 ==");
        foreach (var go in scene.GetRootGameObjects()) sb.AppendLine("  " + go.name + (go.activeSelf ? "" : " [未激活]"));

        sb.AppendLine("\n== Assets 下与招牌相关的 FBX / 预制体 ==");
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Store" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (p.ToLower().Contains("sign") || p.ToLower().Contains("facade") || p.ToLower().Contains("store"))
                sb.AppendLine("  " + p);
        }

        File.WriteAllText(Report, sb.ToString());
        File.WriteAllText(Marker, "v1");
        Debug.Log("[SIGN-DIAG] 已写入 " + Report);
    }
}
