// CS423 融合工程 —— 两场景输入/行走统一（一次性）
// 便利店 Store.unity 与画廊 SampleScene.unity 各做同样两件事：
//   1) rig 根上挂 KeyboardWalk（rig=自身，cam=子级相机）
//   2) XR Device Simulator 根上挂 DeviceSimLocomotionOff（禁掉它的 WASD 位移，避免与 KeyboardWalk 叠加）
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class UnifyInput
{
    const string StorePath = "Assets/Store/Scenes/Store.unity";
    const string GalleryPath = "Assets/Gallery/Scenes/SampleScene.unity";
    const string MarkerRel = "Assets/Store/.unify_input";
    const string ReportPath = @"D:\CS423期末项目资源\06_Preview\unify_input.txt";

    static double deadline;
    static bool started;

    static UnifyInput()
    {
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel))) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (started) return;
        if (EditorApplication.timeSinceStartup > deadline) { EditorApplication.update -= Poll; Debug.Log("[CS423] UnifyInput 超时未执行"); return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        started = true;
        EditorApplication.update -= Poll;
        try { Run(); }
        catch (Exception e) { Debug.LogError("[CS423] UnifyInput 异常: " + e); }
    }

    [MenuItem("Tools/CS423/两场景输入与行走统一")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== 两场景输入与行走统一 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");

        DoScene(StorePath, "便利店", sb);
        DoScene(GalleryPath, "画廊", sb);

        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel), "done", Encoding.UTF8);
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[CS423] UnifyInput 完成\n" + sb.ToString());
    }

    static void DoScene(string path, string label, StringBuilder sb)
    {
        sb.AppendLine("---- " + label + " : " + path);
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        GameObject rig = null, sim = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            if (rig == null && go.name.StartsWith("XR Origin")) rig = go;
            if (sim == null && go.name.StartsWith("XR Device Simulator")) sim = go;
        }

        if (rig == null) sb.AppendLine("  !! 未找到 XR Origin 根对象");
        else
        {
            var cam = rig.GetComponentInChildren<Camera>(true);
            var kw = rig.GetComponent<KeyboardWalk>();
            if (kw == null) { kw = rig.AddComponent<KeyboardWalk>(); sb.AppendLine("  ++ 已挂 KeyboardWalk"); }
            else sb.AppendLine("  .. KeyboardWalk 已存在");
            kw.rig = rig.transform;
            kw.cam = cam;
            sb.AppendLine("     rig=" + rig.name + "  cam=" + (cam != null ? cam.name : "null"));

            var ccs = rig.GetComponentsInChildren<CharacterController>(true);
            sb.AppendLine("     rig 下 CharacterController 数量 = " + ccs.Length);
            foreach (var cc in ccs)
                sb.AppendLine(string.Format("       h={0} r={1} center.y={2}", cc.height, cc.radius, cc.center.y));
        }

        if (sim == null) sb.AppendLine("  !! 未找到 XR Device Simulator 根对象");
        else
        {
            if (sim.GetComponent<DeviceSimLocomotionOff>() == null)
            {
                sim.AddComponent<DeviceSimLocomotionOff>();
                sb.AppendLine("  ++ 已挂 DeviceSimLocomotionOff 到 " + sim.name);
            }
            else sb.AppendLine("  .. DeviceSimLocomotionOff 已存在");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        sb.AppendLine("  保存 = " + EditorSceneManager.SaveScene(scene));
    }
}
