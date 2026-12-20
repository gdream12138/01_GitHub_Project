// 一次性脚本：把编辑器里多开的场景关掉，只保留目标场景（避免 Play 时两套 XR Rig 打架）
// marker: Assets/Store/.single_scene_v1
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SingleSceneKeep
{
    const string Marker = "Assets/Store/.single_scene_v1";
    const string KeepPath = "Assets/Store/Scenes/Store.unity";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\single_scene.txt";

    static SingleSceneKeep() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        var sb = new StringBuilder();
        try
        {
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded || s.path == KeepPath) continue;
                if (s.isDirty)
                {
                    EditorSceneManager.SaveScene(s);
                    sb.AppendLine("先保存了 " + s.name + "（有未保存改动）");
                }
                bool ok = EditorSceneManager.CloseScene(s, true);
                sb.AppendLine($"关闭 {s.name} -> {(ok ? "成功" : "失败")}");
            }
            var keep = SceneManager.GetSceneByPath(KeepPath);
            sb.AppendLine("剩余场景: " + SceneManager.loadedSceneCount + " 个，当前: " +
                          (SceneManager.GetActiveScene().path));
        }
        catch (System.Exception e) { sb.AppendLine("FAILED: " + e); }
        File.WriteAllText(LogPath, sb.ToString());
        UnityEngine.Debug.Log("[SingleScene] " + sb.ToString());
    }
}
