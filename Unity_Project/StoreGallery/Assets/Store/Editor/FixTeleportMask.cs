// CS423 —— 传送射线恢复全层（别穿到货架里）
// 抓取射线要穿过货架，但传送射线不能：否则可以把人传送到货架内部。
// 菜单 Tools/CS423/传送射线恢复
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FixTeleportMask
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_ray_fix3";
    static double deadline;

    static FixTeleportMask()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/传送射线恢复")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (Exception e) { Debug.LogError("[CS423] 传送射线恢复失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (Exception e) { Debug.LogError("[CS423] 传送射线恢复出错: " + e); }
    }

    static void Run()
    {
        int n = 0;
        foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            var tn = mb.GetType().Name;
            if (!tn.Contains("RayInteractor")) continue;
            // 只看传送用的那台
            bool isTeleport = mb.name.ToLower().Contains("teleport") || mb.gameObject.name.ToLower().Contains("teleport");
            if (!isTeleport) continue;

            if (SetAll(mb)) { n++; Debug.Log("[CS423] 传送射线恢复全层: " + mb.name); }
        }
        Debug.Log("[CS423] 传送射线恢复完成，共 " + n + " 台");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
    }

    static bool SetAll(object o)
    {
        bool any = false;
        var p = o.GetType().GetProperty("raycastMask", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (p != null && p.CanWrite)
        {
            try
            {
                if (p.PropertyType == typeof(LayerMask)) { var lm = new LayerMask(); lm.value = -1; p.SetValue(o, lm); any = true; }
                else if (p.PropertyType == typeof(int)) { p.SetValue(o, -1); any = true; }
            }
            catch { }
        }
        var f = o.GetType().GetField("m_RaycastMask", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (f != null)
        {
            try
            {
                if (f.FieldType == typeof(LayerMask)) { var lm = new LayerMask(); lm.value = -1; f.SetValue(o, lm); any = true; }
                else if (f.FieldType == typeof(int)) { f.SetValue(o, -1); any = true; }
            }
            catch { }
        }
        return any;
    }
}
