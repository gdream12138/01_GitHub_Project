// CS423 便利店 —— 布置购物篮
// 在门口右侧放一个开口篮子，挂 StoreBasket，并用 M_Plastic 生成篮壁
// 打开工程后自动执行一次；需要重跑用菜单 Tools/CS423/布置购物篮
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class BasketSetup
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_basket";
    const string MatPath = "Assets/Store/Materials/M_Plastic.mat";
    const string BasketName = "SM_ShoppingBasket";

    // 门口右侧空地（门在 x=-0.9/z=-3，促销台在 x=1.6/z=-2.35 之间留出的空档）
    static readonly Vector3 Pos = new Vector3(0.05f, 0f, -2.50f);

    static int attempts;

    static BasketSetup()
    {
        EditorApplication.delayCall += TryRun;
    }

    [MenuItem("Tools/CS423/布置购物篮")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 购物篮布置失败: " + e); }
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
            Debug.LogError("[CS423] 购物篮布置出错: " + e);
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

        var go = GameObject.Find(BasketName);
        if (go == null)
        {
            go = new GameObject(BasketName);
            if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
        }

        go.transform.position = Pos;
        go.transform.rotation = Quaternion.Euler(0f, -95f, 0f);   // 开口朝走道

        var basket = go.GetComponent<StoreBasket>();
        if (basket == null) basket = go.AddComponent<StoreBasket>();

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        basket.BuildVisual(mat);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 购物篮已放到 " + Pos + "，Play 后把商品拿到它上方松手即可入篮");
    }
}
