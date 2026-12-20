// 确认当前编辑器里装载了哪些场景、每个 XR Rig 属于哪个场景
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

[InitializeOnLoad]
public static class XRDiag2
{
    const string Marker = "Assets/Store/.xr_diag_v2";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\xr_scenes.txt";

    static XRDiag2() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        var sb = new StringBuilder();
        sb.AppendLine("打开的场景数: " + SceneManager.sceneCount);
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            sb.AppendLine($"  [{i}] {s.name}  path={s.path}  loaded={s.isLoaded}  rootCount={s.rootCount}");
        }

        foreach (var o in Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None))
            sb.AppendLine($"XROrigin: {o.name}  scene={o.gameObject.scene.name}  pos={o.transform.position}  camera={o.Camera?.name}");

        foreach (var s in Object.FindObjectsByType<XRDeviceSimulator>(FindObjectsSortMode.None))
            sb.AppendLine($"DeviceSimulator: {s.name}  scene={s.gameObject.scene.name}  active={s.gameObject.activeInHierarchy}");

        // 顶层根对象按场景分组（只看前 20 个，避免刷屏）
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            var roots = s.GetRootGameObjects();
            sb.AppendLine($"\n[{s.name}] 根对象 {roots.Length} 个:");
            for (int j = 0; j < Mathf.Min(roots.Length, 25); j++)
                sb.AppendLine("   - " + roots[j].name);
        }

        File.WriteAllText(LogPath, sb.ToString());
        Debug.Log("[XRDiag2] 写出 " + LogPath);
    }
}
// rerun probe
