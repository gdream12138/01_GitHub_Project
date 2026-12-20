// CS423 便利店 —— 把检视总控挂进场景
// 打开工程后自动执行一次；需要重跑用菜单 Tools/CS423/启用检视交互
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class InspectSetup
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_inspect";
    const string HostName = "Store Interaction";

    static int attempts;

    static InspectSetup()
    {
        EditorApplication.delayCall += TryRun;
    }

    [MenuItem("Tools/CS423/启用检视交互（信息卡 + 归位）")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 检视交互装配失败: " + e); }
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Retry(); return; }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) { Retry(); return; }

        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 检视交互装配出错: " + e);
        }
    }

    static void Retry()
    {
        if (++attempts > 240) return;
        EditorApplication.delayCall += TryRun;
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();

        GameObject host = GameObject.Find(HostName);
        if (host == null)
        {
            host = new GameObject(HostName);
            if (host.scene != scene) SceneManager.MoveGameObjectToScene(host, scene);
        }

        if (host.GetComponent<GrabInteractionHandler>() == null)
            host.AddComponent<GrabInteractionHandler>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 检视交互已挂载到 " + HostName + "，Play 后抓住商品会浮出信息卡");
    }
}
