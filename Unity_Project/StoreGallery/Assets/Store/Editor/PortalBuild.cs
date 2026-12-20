using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// CS423 融合工程 —— 一次性搭建传送门（执行完写 marker；删 marker 可重跑，会覆盖同名对象）
// 便利店：对面街"画廊预留门面"(SM_Block_Gallery_Glass, z=-13.18) 门前 → 画廊
// 画廊  ：入口门套 (DoorPostL/R + DoorLintel, x=-1.40 z=-2.70) → 便利店
[InitializeOnLoad]
public static class PortalBuild
{
    const string StoreScene = "Assets/Store/Scenes/Store.unity";
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.portal_build";
    const string Report = @"D:\CS423期末项目资源\06_Preview\portal_build.txt";

    static readonly StringBuilder log = new StringBuilder();

    static PortalBuild()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.update -= Tick;
            EditorApplication.delayCall += () => EditorApplication.update += Tick;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.timeSinceStartup < 8.0) return;

        EditorApplication.update -= Tick;
        try { Run(); }
        catch (Exception e)
        {
            log.AppendLine("异常: " + e);
            File.WriteAllText(Report, log.ToString());
            Debug.LogError("[CS423] PortalBuild 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 传送门搭建 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");

        var scenes = new[]
        {
            new EditorBuildSettingsScene(StoreScene, true),
            new EditorBuildSettingsScene(GalleryScene, true),
        };
        EditorBuildSettings.scenes = scenes;
        log.AppendLine("Build Settings: [0]" + StoreScene + "  [1]" + GalleryScene);

        // ---------- 便利店：去画廊的门 ----------
        var store = EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);

        MakePortal("Portal_ToGallery", new Vector3(3.40f, 0.00f, -12.30f),
                   new Vector3(3.20f, 2.60f, 0.70f),
                   "SampleScene", new Vector3(-1.40f, -1.44f, -1.90f), Vector3.zero);
        MakeArrival("Portal_Arrival");
        EditorSceneManager.MarkSceneDirty(store);
        EditorSceneManager.SaveScene(store);
        log.AppendLine("便利店: Portal_ToGallery @ (3.40, 0, -12.30) 判定盒 3.20×2.60×0.70");
        log.AppendLine("        → SampleScene 落点 (-1.40, -1.44, -1.90) 面向圆厅");
        log.AppendLine("        PortalDoor=" + CountOf<PortalDoor>(store) + "  PortalArrival=" + CountOf<PortalArrival>(store));

        // ---------- 画廊：回便利店的门 ----------
        var gal = EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);

        MakePortal("Portal_ToStore", new Vector3(-1.40f, -1.47f, -2.70f),
                   new Vector3(2.60f, 2.20f, 0.70f),
                   "Store", new Vector3(3.40f, 0.05f, -11.55f), Vector3.zero);
        MakeArrival("Portal_Arrival");
        EditorSceneManager.MarkSceneDirty(gal);
        EditorSceneManager.SaveScene(gal);
        log.AppendLine("画廊  : Portal_ToStore @ (-1.40, -1.47, -2.70) 判定盒 2.60×2.20×0.70");
        log.AppendLine("        → Store 落点 (3.40, 0.05, -11.55) 面向马路");
        log.AppendLine("        PortalDoor=" + CountOf<PortalDoor>(gal) + "  PortalArrival=" + CountOf<PortalArrival>(gal));

        EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);

        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 传送门搭建完成，报告 " + Report);
        AssetDatabase.Refresh();
    }

    static void MakePortal(string name, Vector3 pos, Vector3 size,
                           string targetScene, Vector3 spawnPos, Vector3 spawnEuler)
    {
        var old = GameObject.Find(name);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var go = new GameObject(name);
        go.transform.position = pos;

        var pd = go.AddComponent<PortalDoor>();
        pd.targetScene = targetScene;
        pd.spawnPos = spawnPos;
        pd.spawnEuler = spawnEuler;
        pd.size = size;
        pd.startSuppress = 1.5f;
    }

    static void MakeArrival(string name)
    {
        var old = GameObject.Find(name);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var go = new GameObject(name);
        go.AddComponent<PortalArrival>();
    }

    static int CountOf<T>(Scene s) where T : Component
    {
        int n = 0;
        foreach (var root in s.GetRootGameObjects())
            n += root.GetComponentsInChildren<T>(true).Length;
        return n;
    }
}
