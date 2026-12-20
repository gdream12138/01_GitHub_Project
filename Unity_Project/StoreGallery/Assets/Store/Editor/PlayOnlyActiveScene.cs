// 防止再踩：Play 时只播放「当前激活场景」，自动收起其它已打开场景。
// 背景：Unity 在编辑器里按 Play 会把所有已打开场景一起播放；Store + SampleScene 同时打开时，
// 场景里会同时存在两套 XR Rig / 两个 XRInteractionManager / 两个 Device Simulator，
// 表现为手柄射线和传送门都失效（日志里会出现 "There are 2 audio listeners"、"2 个模拟器"）。
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PlayOnlyActiveScene
{
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\play_guard.txt";

    static PlayOnlyActiveScene()
    {
        EditorApplication.playModeStateChanged -= OnStateChanged;
        EditorApplication.playModeStateChanged += OnStateChanged;
    }

    static void OnStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode) return;
        if (SceneManager.sceneCount <= 1) return;

        var active = SceneManager.GetActiveScene();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Play 前收起多余场景（保留 " + active.name + "）");
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded || s == active) continue;
            if (s.isDirty)
            {
                EditorSceneManager.SaveScene(s);
                sb.AppendLine("  已保存 " + s.name);
            }
            bool ok = EditorSceneManager.CloseScene(s, true);
            sb.AppendLine("  关闭 " + s.name + " -> " + (ok ? "成功" : "失败"));
        }
        File.WriteAllText(LogPath, sb.ToString());
        Debug.Log("[PlayGuard] " + sb.ToString());
    }
}
