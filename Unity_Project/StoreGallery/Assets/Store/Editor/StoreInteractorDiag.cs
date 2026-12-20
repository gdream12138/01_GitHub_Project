// 一次性诊断：列出便利店场景里 XR Rig 的交互器构成
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[InitializeOnLoad]
public static class StoreInteractorDiag
{
    const string Marker = "Assets/Store/.interactor_diag_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Report = @"D:\CS423期末项目资源\06_Preview\store_interactors.txt";

    static StoreInteractorDiag() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("[DIAG] 非 Store 场景"); return; }

        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();

        sb.AppendLine("== 所有交互器（含未激活）==");
        foreach (var b in Object.FindObjectsByType<XRBaseInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var t = b.transform;
            var chain = new StringBuilder();
            var p = t;
            while (p != null && chain.Length < 120) { chain.Insert(0, p.name + "/"); p = p.parent; }
            sb.AppendLine(string.Format("  {0,-28} type={1,-22} activeSelf={2} activeInHier={3} enabled={4}",
                b.name, b.GetType().Name, b.gameObject.activeSelf, b.gameObject.activeInHierarchy, b.enabled));
            sb.AppendLine("      路径: " + chain);
            if (b is XRRayInteractor r)
                sb.AppendLine(string.Format("      raycastMask=0x{0:X} maxDist={1:F2} lineType={2}",
                    r.raycastMask.value, r.maxRaycastDistance, r.lineType));
        }

        sb.AppendLine();
        sb.AppendLine("== XR Origin 层级（3 层）==");
        foreach (var root in scene.GetRootGameObjects())
        {
            if (!root.name.ToLower().Contains("xr") && !root.name.ToLower().Contains("rig")) continue;
            sb.AppendLine("根: " + root.name + " active=" + root.activeInHierarchy);
            Dump(root.transform, 1, sb, 3);
        }

        File.WriteAllText(Report, sb.ToString());
        File.WriteAllText(Marker, "v1");
        Debug.Log("[DIAG] 交互器构成已写入 " + Report);
    }

    static void Dump(Transform t, int depth, StringBuilder sb, int maxDepth)
    {
        sb.AppendLine(new string(' ', depth * 2) + "- " + t.name +
                      (t.gameObject.activeSelf ? "" : "  [未激活]") +
                      (t.GetComponent<Collider>() != null ? "  [collider]" : ""));
        if (depth >= maxDepth) return;
        for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), depth + 1, sb, maxDepth);
    }
}
