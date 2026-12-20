// CS423 便利店 —— 抓取手感调整
// 1) 把双手交互器的选择触发方式改成 Toggle：按一次抓住，再按一次松开（原来是按住才抓）
// 2) 给左右手柄加 HandRayVisual：一条可见射线 + 命中点，指向商品变绿
// 打开工程后自动执行一次；需要重跑用菜单 Tools/CS423/调整抓取手感
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;

[InitializeOnLoad]
public static class VRInteractionTuner
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_tuned";

    static int attempts;

    static VRInteractionTuner()
    {
        EditorApplication.delayCall += TryRun;
    }

    [MenuItem("Tools/CS423/调整抓取手感（切换式抓取 + 瞄准射线）")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 手感调整失败: " + e); }
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Retry(); return; }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) { Retry(); return; }
        if (Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None).Length == 0) { Retry(); return; }

        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 手感调整出错: " + e);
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
        var origin = Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None)[0];
        var rig = origin.gameObject;

        int switched = 0;
        foreach (var mb in rig.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            var so = new SerializedObject(mb);
            var prop = so.FindProperty("m_SelectActionTrigger");
            if (prop == null || prop.propertyType != SerializedPropertyType.Enum) continue;

            int toggleIndex = -1;
            for (int i = 0; i < prop.enumNames.Length; i++)
                if (prop.enumNames[i] == "Toggle") { toggleIndex = i; break; }
            if (toggleIndex < 0) continue;

            if (prop.enumValueIndex != toggleIndex)
            {
                prop.enumValueIndex = toggleIndex;
                so.ApplyModifiedPropertiesWithoutUndo();
                switched++;
                Debug.Log("[CS423] 切换式抓取: " + mb.GetType().Name + " @ " + mb.gameObject.name);
            }
        }

        int hands = 0;
        foreach (var n in new[] { "Left Controller", "Right Controller" })
        {
            var t = FindDeep(rig.transform, n);
            if (t == null) { Debug.LogWarning("[CS423] 没找到 " + n); continue; }
            if (t.GetComponent<HandRayVisual>() == null) t.gameObject.AddComponent<HandRayVisual>();
            hands++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 手感调整完成：切换式抓取 " + switched + " 个交互器，" + hands + " 只手加了瞄准射线");
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
