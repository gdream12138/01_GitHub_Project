// CS423 便利店 —— 背包 + 结账流程装配
// 1) 给 Store Interaction 挂 InventorySystem / PlayerInputRouter
// 2) 给收银机（SM_Register）加碰撞体 + XRSimpleInteractable + CheckoutRegister
// 3) 门口篮子退化成纯摆件（去掉旧的收纳逻辑）
// 打开工程后自动执行一次；需要重跑用菜单 Tools/CS423/装配背包与结账
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class ShopFlowSetup
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_shopflow";
    const string HostName = "Store Interaction";
    const string RegisterName = "SM_Register";
    const string BasketName = "SM_ShoppingBasket";

    static int attempts;

    static ShopFlowSetup()
    {
        EditorApplication.delayCall += TryRun;
    }

    [MenuItem("Tools/CS423/装配背包与结账")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 背包流程装配失败: " + e); }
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
            Debug.LogError("[CS423] 背包流程装配出错: " + e);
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

        // 1) 交互总控上补背包系统与输入路由
        var host = GameObject.Find(HostName);
        if (host == null)
        {
            host = new GameObject(HostName);
            if (host.scene != scene) SceneManager.MoveGameObjectToScene(host, scene);
        }
        if (host.GetComponent<GrabInteractionHandler>() == null) host.AddComponent<GrabInteractionHandler>();
        if (host.GetComponent<InventorySystem>() == null) host.AddComponent<InventorySystem>();
        if (host.GetComponent<PlayerInputRouter>() == null) host.AddComponent<PlayerInputRouter>();

        // 2) 收银机
        var register = GameObject.Find(RegisterName);
        if (register == null)
        {
            Debug.LogWarning("[CS423] 场景里找不到 " + RegisterName);
        }
        else
        {
            if (register.GetComponent<Collider>() == null)
            {
                var rend = register.GetComponent<Renderer>();
                var box = register.AddComponent<BoxCollider>();
                if (rend != null)
                {
                    box.center = rend.localBounds.center;
                    box.size = rend.localBounds.size;
                }
            }
            if (register.GetComponent<XRSimpleInteractable>() == null) register.AddComponent<XRSimpleInteractable>();
            if (register.GetComponent<CheckoutRegister>() == null) register.AddComponent<CheckoutRegister>();
            Debug.Log("[CS423] 收银机已可交互：" + register.transform.position);
        }

        // 3) 门口篮子变摆件
        var basket = GameObject.Find(BasketName);
        if (basket != null)
        {
            var old = basket.GetComponent<StoreBasket>();
            if (old != null) Object.DestroyImmediate(old);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 背包 + 结账装配完成：扳机/F 入包，I 开背包，射线点收银机结账");
    }
}
