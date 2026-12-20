using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// CS423 融合工程 —— 把画廊出生点与返回传送门都移到西侧 GardenDoor（一次性）
// 门叶 x=-22.38 / 门套 x=-22.20，开口 z 0.06~1.34，厅内地板 y=-1.47
[InitializeOnLoad]
public static class PortalMove
{
    const string StoreScene = "Assets/Store/Scenes/Store.unity";
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.portal_move";
    const string Report = @"D:\CS423期末项目资源\06_Preview\portal_move.txt";

    // 画廊侧落点：门内 1.1 m，面朝 +X（进厅方向）
    static readonly Vector3 GallerySpawn = new Vector3(-21.10f, -1.44f, 0.62f);
    static readonly Vector3 GallerySpawnEuler = new Vector3(0f, 90f, 0f);

    static readonly StringBuilder log = new StringBuilder();

    static PortalMove()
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
            Debug.LogError("[CS423] PortalMove 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 传送门移位到 GardenDoor " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");

        // ---------- 便利店：只改"去画廊"的落点 ----------
        var store = EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);
        foreach (var d in UnityEngine.Object.FindObjectsByType<PortalDoor>(FindObjectsInactive.Include))
        {
            log.AppendLine("Store 门 " + d.name + " 旧落点 " + d.spawnPos.ToString("F2"));
            if (d.targetScene == "SampleScene")
            {
                d.spawnPos = GallerySpawn;
                d.spawnEuler = GallerySpawnEuler;
                log.AppendLine("        新落点 " + d.spawnPos.ToString("F2") + " 朝向 " + GallerySpawnEuler.ToString("F1"));
            }
        }
        EditorSceneManager.MarkSceneDirty(store);
        EditorSceneManager.SaveScene(store);

        // ---------- 画廊：删旧返回门，在 GardenDoor 建新返回门 + 移出生点 ----------
        var gal = EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);

        foreach (var d in UnityEngine.Object.FindObjectsByType<PortalDoor>(FindObjectsInactive.Include))
        {
            log.AppendLine("Gallery 旧门 " + d.name + " @" + d.transform.position.ToString("F2") + " 已移除");
            UnityEngine.Object.DestroyImmediate(d.gameObject);
        }

        var doorGo = new GameObject("Portal_ToStore");
        doorGo.transform.position = new Vector3(-22.20f, -1.47f, 0.62f);
        doorGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // 本地 +Z 指向世界 +X
        var pd = doorGo.AddComponent<PortalDoor>();
        pd.targetScene = "Store";
        pd.spawnPos = new Vector3(3.40f, 0.05f, -11.55f);
        pd.spawnEuler = Vector3.zero;
        pd.size = new Vector3(1.30f, 2.20f, 0.70f);   // 本地 x=门宽(世界 z)、本地 z=进深(世界 x)
        pd.startSuppress = 1.5f;
        pd.debugLog = false;
        log.AppendLine("Gallery 新门 Portal_ToStore @ (-22.20, -1.47, 0.62) 旋转Y90 盒子 1.30×2.20×0.70");

        var kw = UnityEngine.Object.FindAnyObjectByType<KeyboardWalk>();
        if (kw != null)
        {
            var t = kw.transform;
            log.AppendLine("画廊出生点（改前） " + t.position.ToString("F2"));
            var cc = t.GetComponent<CharacterController>();
            if (cc == null) cc = t.GetComponentInChildren<CharacterController>();
            if (cc != null) cc.enabled = false;
            t.position = GallerySpawn;
            t.rotation = Quaternion.Euler(GallerySpawnEuler);
            if (cc != null) cc.enabled = true;
            log.AppendLine("画廊出生点（改后） " + t.position.ToString("F2") + " 朝向 +X");
        }
        else log.AppendLine("画廊：找不到 rig");

        EditorSceneManager.MarkSceneDirty(gal);
        EditorSceneManager.SaveScene(gal);

        // ---------- 校验落地结果 ----------
        foreach (var d in UnityEngine.Object.FindObjectsByType<PortalDoor>(FindObjectsInactive.Include))
            log.AppendLine("校验 画廊门 " + d.name + " 目标=" + d.targetScene +
                           " 占地 " + d.transform.position.ToString("F2") +
                           " 盒 " + d.size.ToString("F2"));

        EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 传送门移位完成，见 " + Report);
    }
}
