// CS423 —— 交互修复 + 性能调整
// 起因：上一版把店内 574 个对象放进 Indoor 层(9)，手柄射线/近身抓取的 LayerMask 打不中它们，抓取失灵。
// 改为反向做法：室内全部回到 Default，只把"室外街区"放进 Street 层(10)，两盏平行光只照 10。
// 同时把各 Interaction 组件的 LayerMask 统一放开（-1 / Everything），并压低阴影开销、给街区开静态合批。
// 菜单 Tools/CS423/修复交互与性能
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FixInteractive
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_interactive_fix";
    const int StreetLayer = 10;
    static double deadline;

    static FixInteractive()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 900.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/修复交互与性能")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (Exception e) { Debug.LogError("[CS423] 修复失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        if (GameObject.Find("Store_Street_Set") == null) return;

        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (Exception e) { Debug.LogError("[CS423] 修复出错: " + e); }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();

        // ---------- 1) 室内恢复 Default ----------
        int restored = 0;
        foreach (var name in new[] { "Store", "Store_Counter_Set", "Checkout_Interact" })
        {
            var root = GameObject.Find(name);
            if (root == null) continue;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.gameObject.layer != 0) { t.gameObject.layer = 0; restored++; }
            }
        }
        Debug.Log("[CS423] 室内对象回到 Default: " + restored + " 个");

        // ---------- 2) 街区单独一个层 ----------
        var street = GameObject.Find("Store_Street_Set");
        int streetCount = 0;
        foreach (var t in street.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = StreetLayer;
            streetCount++;
        }
        Debug.Log("[CS423] 街区对象归入 Street 层(" + StreetLayer + "): " + streetCount + " 个");

        // ---------- 3) 平行光只照街区 ----------
        int mask = 1 << StreetLayer;
        foreach (var n in new[] { "LGT_Sun", "LGT_Fill" })
        {
            var go = GameObject.Find(n);
            if (go == null) continue;
            var l = go.GetComponent<Light>();
            if (l != null) l.cullingMask = mask;
        }

        // 相机必须能看到街区层
        foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            if (cam.cullingMask == 0) cam.cullingMask = ~0;
            cam.cullingMask |= mask;
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        // ---------- 4) 交互组件的 LayerMask 统一放开 ----------
        int touched = 0, interactables = 0;
        foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            string tn = mb.GetType().Name;
            if (tn.Contains("Interactor"))
            {
                if (SetLayerMaskProp(mb, "raycastMask", -1)) touched++;
                if (SetInteractionLayersEverything(mb)) touched++;
                // 传送射线的可传送层
                SetLayerMaskProp(mb, "teleportLayerMask", -1);
            }
            else if (tn.Contains("GrabInteractable") || tn.Contains("SimpleInteractable") || tn.Contains("Interactable"))
            {
                if (SetInteractionLayersEverything(mb)) interactables++;
            }
        }
        Debug.Log("[CS423] 交互器 mask 已放开 " + touched + " 项，可交互体 " + interactables + " 项");

        // ---------- 5) 性能：阴影距离 + 街区静态合批 ----------
        QualitySettings.shadowDistance = 22f;
        var sun = GameObject.Find("LGT_Sun");
        if (sun != null)
        {
            var l = sun.GetComponent<Light>();
            if (l != null) { l.shadows = LightShadows.Soft; l.shadowStrength = 0.48f; }
        }
        var fill = GameObject.Find("LGT_Fill");
        if (fill != null)
        {
            var l = fill.GetComponent<Light>();
            if (l != null) l.shadows = LightShadows.None;
        }

        int batched = 0;
        foreach (var r in street.GetComponentsInChildren<Renderer>(true))
        {
            var go = r.gameObject;
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            GameObjectUtility.SetStaticEditorFlags(go, flags | StaticEditorFlags.BatchingStatic);
            batched++;
        }
        Debug.Log("[CS423] 街区静态合批标记 " + batched + " 个渲染器；阴影距离 22 m");

        // ---------- 6) 关掉室内点光源的实时阴影（点光阴影是 6 面 cube，最费） ----------
        int pointLights = 0, shadowLights = 0;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (l.type == LightType.Directional) continue;
            pointLights++;
            if (l.shadows != LightShadows.None)
            {
                l.shadows = LightShadows.None;
                shadowLights++;
            }
        }
        Debug.Log("[CS423] 室内非平行光 " + pointLights + " 盏，关掉实时阴影 " + shadowLights + " 盏");

        // ---------- 7) 渲染质量档位压一档，保证模拟器不卡 ----------
        QualitySettings.pixelLightCount = 4;
        QualitySettings.antiAliasing = 2;
        Debug.Log("[CS423] 每像素灯光上限 4，MSAA 2x");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[CS423] 交互与性能修复完成");
    }

    // ---- 反射工具：不依赖 XRI 具体类型，避免编译失败 ----

    static bool SetLayerMaskProp(Component c, string prop, int value)
    {
        var p = c.GetType().GetProperty(prop, BindingFlags.Public | BindingFlags.Instance);
        if (p == null || !p.CanWrite) return false;
        var t = p.PropertyType;
        if (t == typeof(LayerMask))
        {
            var lm = new LayerMask();
            lm.value = value;
            p.SetValue(c, lm);
            return true;
        }
        if (t == typeof(int)) { p.SetValue(c, value); return true; }
        return false;
    }

    static bool SetInteractionLayersEverything(Component c)
    {
        var p = c.GetType().GetProperty("interactionLayers", BindingFlags.Public | BindingFlags.Instance);
        if (p == null || !p.CanWrite) return false;
        var t = p.PropertyType;
        var ev = t.GetProperty("Everything", BindingFlags.Public | BindingFlags.Static);
        if (ev == null) return false;
        p.SetValue(c, ev.GetValue(null));
        return true;
    }
}
