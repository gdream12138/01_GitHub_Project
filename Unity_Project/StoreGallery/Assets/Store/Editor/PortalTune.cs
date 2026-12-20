using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// CS423 融合工程 —— 调整 GardenDoor 传送门的判定盒与落点（一次性）
// 实测：角色在西侧被墙挡在 x≈-21.58，所以盒子必须覆盖到 -21.4 以东；
// 落点同时退到 x=-20.60，保证出生时在盒外，且不在墙角里。
// 注意：不要和 PortalSmokeTest 同时挂新的 marker，否则会抢在进 Play 模式后执行而报错。
[InitializeOnLoad]
public static class PortalTune
{
    const string StoreScene = "Assets/Store/Scenes/Store.unity";
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.portal_tune";
    const string Report = @"D:\CS423期末项目资源\06_Preview\portal_tune.txt";

    static readonly Vector3 GallerySpawn = new Vector3(-20.60f, -1.44f, 0.62f);
    static readonly Vector3 GallerySpawnEuler = new Vector3(0f, 90f, 0f);

    static readonly StringBuilder log = new StringBuilder();

    static PortalTune()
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
            Debug.LogError("[CS423] PortalTune 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 传送门判定盒微调 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");

        var store = EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);
        foreach (var d in UnityEngine.Object.FindObjectsByType<PortalDoor>(FindObjectsInactive.Include))
        {
            if (d.targetScene != "SampleScene") continue;
            d.spawnPos = GallerySpawn;
            d.spawnEuler = GallerySpawnEuler;
            log.AppendLine("Store " + d.name + " 落点 → " + d.spawnPos.ToString("F2") + " 朝向(0,90,0)");
        }
        EditorSceneManager.MarkSceneDirty(store);
        EditorSceneManager.SaveScene(store);

        var gal = EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);
        foreach (var d in UnityEngine.Object.FindObjectsByType<PortalDoor>(FindObjectsInactive.Include))
        {
            d.transform.position = new Vector3(-21.95f, -1.47f, 0.62f);
            d.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            d.size = new Vector3(1.30f, 2.20f, 1.20f);
            log.AppendLine("Gallery " + d.name + " 门位 → " + d.transform.position.ToString("F2") +
                           " 盒子 " + d.size.ToString("F2") + "（世界 x 覆盖 -22.55 ~ -21.35）");
        }

        var kw = UnityEngine.Object.FindAnyObjectByType<KeyboardWalk>();
        if (kw != null)
        {
            var t = kw.transform;
            var cc = t.GetComponent<CharacterController>();
            if (cc == null) cc = t.GetComponentInChildren<CharacterController>();
            if (cc != null) cc.enabled = false;
            t.position = GallerySpawn;
            t.rotation = Quaternion.Euler(GallerySpawnEuler);
            if (cc != null) cc.enabled = true;
            log.AppendLine("画廊出生点 → " + t.position.ToString("F2") + " 朝向 +X");
        }

        EditorSceneManager.MarkSceneDirty(gal);
        EditorSceneManager.SaveScene(gal);
        EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 判定盒微调完成");
    }
}
