// CS423 —— 结账交互点位置纠偏
// 场景整体是 X 镜像的（FBX 导出所致），交互点一旦落在 +x 侧就自动翻到 -x 侧
// 幂等：位置正确时什么都不做
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CheckoutFix
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Target = "Checkout_Interact";

    static CheckoutFix()
    {
        EditorApplication.delayCall += TryFix;
    }

    static void TryFix()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryFix;
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) return;

        var go = GameObject.Find(Target);
        if (go == null) return;

        var p = go.transform.position;
        if (p.x <= 0f) return;   // 已经在镜像后的正确一侧

        go.transform.position = new Vector3(-p.x, p.y, p.z);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 结账交互点已纠偏至 " + go.transform.position);
    }
}
