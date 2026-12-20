// CS423 —— 抓取射线穿透结构件（第二步）
// 上一步只改到了 XRRayInteractor 本体；Near-Far 交互器的物理射线掩码在 CurveInteractionCaster 上，
// Poke 交互器在 physicsLayerMask 上。这里把这些投射组件一起排除 Solid 层(11)。
// 菜单 Tools/CS423/射线穿透结构件2
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FixGrabRay2
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_ray_fix2";
    const int SolidLayer = 11;
    static double deadline;

    static FixGrabRay2()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/射线穿透结构件2")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (Exception e) { Debug.LogError("[CS423] 射线修复2失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (Exception e) { Debug.LogError("[CS423] 射线修复2出错: " + e); }
    }

    static void Run()
    {
        int mask = ~(1 << SolidLayer);
        int touched = 0;

        foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            var tn = mb.GetType().Name;
            bool isCaster = tn.Contains("Caster") || tn.Contains("Raycast") || tn.Contains("Curve");
            bool isPoke = tn.Contains("PokeInteractor");
            bool isInteractor = tn.Contains("Interactor") && !tn.Contains("Affordance") && !tn.Contains("LineVisual");
            if (!isCaster && !isPoke && !isInteractor) continue;

            bool any = false;
            foreach (var pn in new[] { "raycastMask", "physicsLayerMask", "raycastLayerMask" })
                if (TrySetProperty(mb, pn, mask)) { any = true; touched++; }
            foreach (var fn in new[] { "m_RaycastMask", "m_PhysicsLayerMask", "m_RaycastLayerMask" })
                if (TrySetField(mb, fn, mask)) { any = true; touched++; }

            if (any) Debug.Log("[CS423] 已排除 Solid 层: " + tn + " @ " + mb.name);
        }
        Debug.Log("[CS423] 投射组件 mask 改写次数 " + touched);

        // 结构件层再确认一遍
        var store = GameObject.Find("Store");
        int solid = 0;
        if (store != null)
        {
            foreach (var t in store.GetComponentsInChildren<Transform>(true))
                if (t.GetComponent<Collider>() != null && t.gameObject.layer == SolidLayer) solid++;
        }
        Debug.Log("[CS423] Solid 层上的结构件 " + solid + " 个");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
        Debug.Log("[CS423] 射线穿透结构件2 完成");
    }

    static bool TrySetProperty(object o, string name, int value)
    {
        var p = o.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (p == null || !p.CanWrite) return false;
        try
        {
            if (p.PropertyType == typeof(LayerMask)) { var lm = new LayerMask(); lm.value = value; p.SetValue(o, lm); }
            else if (p.PropertyType == typeof(int)) p.SetValue(o, value);
            else return false;
            return true;
        }
        catch { return false; }
    }

    static bool TrySetField(object o, string name, int value)
    {
        var f = o.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (f == null) return false;
        try
        {
            if (f.FieldType == typeof(LayerMask)) { var lm = new LayerMask(); lm.value = value; f.SetValue(o, lm); }
            else if (f.FieldType == typeof(int)) f.SetValue(o, value);
            else return false;
            return true;
        }
        catch { return false; }
    }
}
