// CS423 便利店场景 —— VR 交互骨架自动装配
// 依赖：XR Interaction Toolkit 3.6.0 的 Starter Assets / XR Device Simulator 示例（已复制到 Assets/Samples）
// 作用：往已生成的 Store.unity 里放入 XR Origin（含双手控制器）、地面瞬移区域、设备模拟器，
//       并给 457 件商品加上碰撞体 + 运动学刚体 + 抓取组件
// 打开工程后自动执行一次；需要重跑用菜单 Tools/CS423/搭建 VR 交互
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

[InitializeOnLoad]
public static class VRSetupBuilder
{
    const string Root = "Assets/Store";
    const string ScenePath = Root + "/Scenes/Store.unity";
    const string Marker = Root + "/.vr_done";
    const string SampleRoot = "Assets/Samples";

    // 门店内部净尺寸 8.0-2*0.15 × 6.0-2*0.15
    static readonly Vector3 TeleportSize = new Vector3(7.6f, 0.04f, 5.6f);
    static readonly Vector3 RigPos = new Vector3(0.9f, 0f, -4.0f);   // 店门外人行道，面朝店门（进店要先推门）
    const float EyeHeight = 1.6f;

    static int attempts;

    static VRSetupBuilder()
    {
        EditorApplication.delayCall += TryBuild;
    }

    [MenuItem("Tools/CS423/搭建 VR 交互（XR Origin + 瞬移 + 抓取）")]
    public static void Rebuild()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Build(); }
        catch (System.Exception e) { Debug.LogError("[CS423] VR 装配失败: " + e); }
    }

    static void TryBuild()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Retry(); return; }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) { Retry(); return; }                 // 等 Store 场景被打开
        if (FindPrefab("XR Origin (XR Rig).prefab") == null) { Retry(); return; }  // 等示例导入完成

        try
        {
            Build();
            File.WriteAllText(Marker, "v1");
            AssetDatabase.Refresh();
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] VR 自动装配失败: " + e);
        }
    }

    static void Retry()
    {
        if (++attempts > 240)
        {
            Debug.LogWarning("[CS423] VR 自动装配超时。请用菜单 Tools/CS423/搭建 VR 交互 手动执行。");
            return;
        }
        EditorApplication.delayCall += TryBuild;
    }

    static string FindPrefab(string fileName)
    {
        if (!Directory.Exists(SampleRoot)) return null;
        foreach (var f in Directory.GetFiles(SampleRoot, fileName, SearchOption.AllDirectories))
            return f.Replace('\\', '/');
        return null;
    }

    static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // 1) XR Origin（含相机、双手控制器、瞬移与直接抓取交互器）
        var rig = SetupRig(scene);

        // 2) 交互管理器（预制体一般自带，缺失时补一个）
        if (Object.FindObjectsByType<XRInteractionManager>(FindObjectsSortMode.None).Length == 0)
        {
            var mgr = new GameObject("XR Interaction Manager");
            mgr.AddComponent<XRInteractionManager>();
            if (mgr.scene != scene) SceneManager.MoveGameObjectToScene(mgr, scene);
            Debug.Log("[CS423] 补建 XR Interaction Manager");
        }

        // 3) 地面瞬移区域
        SetupTeleportArea(scene);

        // 4) 商品抓取
        int grabCount = SetupGrabbables(scene);

        // 5) 设备模拟器（键鼠模拟头显 + 手柄）
        SetupSimulator(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] VR 骨架装配完成：XR Origin + 瞬移区域 + " + grabCount + " 件可抓取商品 + XR Device Simulator");
    }

    static GameObject SetupRig(Scene scene)
    {
        var existing = Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None);
        if (existing.Length > 0) return existing[0].gameObject;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FindPrefab("XR Origin (XR Rig).prefab"));
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        rig.name = "XR Origin (XR Rig)";
        rig.transform.position = RigPos;
        rig.transform.rotation = Quaternion.identity;

        // 站着的高度：把 Camera Offset 抬到 1.6 m（接真机时可改回 0）
        var offset = rig.transform.Find("Camera Offset");
        if (offset != null)
        {
            var p = offset.localPosition;
            if (p.y < 0.1f) offset.localPosition = new Vector3(p.x, EyeHeight, p.z);
        }

        // 去掉原先的预览相机，避免两台相机同时渲染
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (cam.transform.IsChildOf(rig.transform)) continue;
            if (cam.gameObject.name == "Main Camera") Object.DestroyImmediate(cam.gameObject);
        }

        Debug.Log("[CS423] 放置 XR Origin 于 " + RigPos + "，眼高 " + EyeHeight + " m");
        return rig;
    }

    static void SetupTeleportArea(Scene scene)
    {
        Transform old = null;
        foreach (var t in scene.GetRootGameObjects())
        {
            if (t.name == "TeleportArea") { old = t.transform; break; }
        }
        GameObject go = old != null ? old.gameObject : new GameObject("TeleportArea");
        if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);

        go.transform.position = new Vector3(0f, 0f, 0f);
        go.transform.rotation = Quaternion.identity;

        var bc = go.GetComponent<BoxCollider>();
        if (bc == null) bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.02f, 0f);
        bc.size = TeleportSize;

        if (go.GetComponent<TeleportationArea>() == null) go.AddComponent<TeleportationArea>();
    }

    static int SetupGrabbables(Scene scene)
    {
        var store = GameObject.Find("Store");
        if (store == null)
        {
            Debug.LogError("[CS423] 场景里找不到 Store 根节点");
            return 0;
        }

        var all = store.GetComponentsInChildren<Transform>(true);
        var props = new List<Transform>();
        foreach (var t in all)
            if (t.name.StartsWith("PROP_")) props.Add(t);

        int count = 0;
        for (int i = 0; i < props.Count; i++)
        {
            var go = props[i].gameObject;

            if (go.GetComponent<Collider>() == null)
            {
                var rend = go.GetComponent<Renderer>();
                var box = go.AddComponent<BoxCollider>();
                if (rend != null)
                {
                    box.center = rend.localBounds.center;
                    box.size = rend.localBounds.size;
                }
            }

            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;      // 运动学：不会被重力拖下货架
            rb.useGravity = false;
            rb.mass = 0.2f;

            if (go.GetComponent<XRGrabInteractable>() == null) go.AddComponent<XRGrabInteractable>();
            count++;

            if (i % 100 == 0)
                EditorUtility.DisplayProgressBar("CS423", "配置可抓取商品 " + i + "/" + props.Count, (float)i / props.Count);
        }
        EditorUtility.ClearProgressBar();

        Debug.Log("[CS423] 可抓取商品: " + count + " 件（其余结构件不加碰撞）");
        return count;
    }

    static void SetupSimulator(Scene scene)
    {
        if (Object.FindObjectsByType<XRDeviceSimulator>(FindObjectsSortMode.None).Length > 0) return;

        var path = FindPrefab("XR Device Simulator.prefab");
        if (path == null)
        {
            Debug.LogWarning("[CS423] 未找到 XR Device Simulator 预制体，键鼠模拟不可用");
            return;
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var sim = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        sim.name = "XR Device Simulator";
        sim.transform.position = Vector3.zero;
        Debug.Log("[CS423] 已放入 XR Device Simulator（运行时用键鼠模拟头显与手柄）");
    }
}
