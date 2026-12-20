// CS423 —— 抓取射线穿透结构件
// 起因：给货架/冷柜/促销台加 BoxCollider 后，射线先撞到货架外壳就停了，抓不到货架上的商品。
// 做法：结构件放到 Solid 层(11)，仍挡玩家（层碰撞矩阵默认全开），
//       但把所有交互器的射线 mask 排除 11，射线直接穿到商品。
// 菜单 Tools/CS423/射线穿透结构件
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FixGrabRay
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_ray_fix";
    const int SolidLayer = 11;
    static double deadline;

    static readonly string[] SolidPrefixes =
    {
        "SM_Shelf", "SM_Fridge_Body", "SM_Promo", "SM_Basket_Stack", "SM_DoorFrame",
    };

    static FixGrabRay()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/射线穿透结构件")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (Exception e) { Debug.LogError("[CS423] 射线修复失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (Exception e) { Debug.LogError("[CS423] 射线修复出错: " + e); }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        var store = GameObject.Find("Store");
        if (store == null) { Debug.LogError("[CS423] 找不到 Store"); return; }

        // 1) 结构件挪到 Solid 层
        int moved = 0;
        foreach (var t in store.GetComponentsInChildren<Transform>(true))
        {
            bool match = false;
            foreach (var p in SolidPrefixes)
                if (t.name.StartsWith(p)) { match = true; break; }
            if (!match) continue;
            if (t.GetComponent<Collider>() == null) continue;
            t.gameObject.layer = SolidLayer;
            moved++;
        }
        Debug.Log("[CS423] 结构件挪到 Solid 层(" + SolidLayer + "): " + moved + " 个");

        // 2) 所有交互器射线 mask 排除 Solid 层
        int mask = ~(1 << SolidLayer);
        int tried = 0, ok = 0;
        var reported = new HashSet<string>();

        foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            var tn = mb.GetType().Name;
            bool isInteractor = tn.Contains("Interactor") && !tn.Contains("Affordance") && !tn.Contains("LineVisual");
            if (!isInteractor) continue;

            if (!reported.Contains(tn))
            {
                reported.Add(tn);
                Debug.Log("[CS423] " + tn + " 的 Mask 成员: " + DescribeMaskMembers(mb.GetType()));
            }

            // 属性
            foreach (var propName in new[] { "raycastMask", "raycastLayerMask", "raycastTriggerInteraction" })
            {
                if (propName == "raycastTriggerInteraction") continue;
                if (TrySetProperty(mb, propName, mask)) { tried++; ok++; }
            }
            // 字段（含私有）
            foreach (var fName in new[] { "m_RaycastMask", "m_RaycastLayerMask" })
            {
                if (TrySetField(mb, fName, mask)) { tried++; ok++; }
            }
        }
        Debug.Log("[CS423] 交互器射线 mask 改写：尝试 " + tried + " 次，成功 " + ok + " 次");

        // 3) 层碰撞矩阵确保仍能挡人（Solid 与 Default 保持碰撞）
        Physics.IgnoreLayerCollision(SolidLayer, 0, false);
        Debug.Log("[CS423] Solid 层与 Default 碰撞=" + !Physics.GetIgnoreLayerCollision(SolidLayer, 0));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 射线穿透结构件 完成");
    }

    static string DescribeMaskMembers(Type t)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            if (p.Name.ToLower().Contains("mask")) sb.Append("P:" + p.Name + " ");
        foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            if (f.Name.ToLower().Contains("mask")) sb.Append("F:" + f.Name + " ");
        return sb.Length == 0 ? "(无 mask 成员)" : sb.ToString();
    }

    static bool TrySetProperty(object o, string name, int value)
    {
        var p = o.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (p == null || !p.CanWrite) return false;
        try
        {
            if (p.PropertyType == typeof(LayerMask))
            {
                var lm = new LayerMask(); lm.value = value; p.SetValue(o, lm);
            }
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
            if (f.FieldType == typeof(LayerMask))
            {
                var lm = new LayerMask(); lm.value = value; f.SetValue(o, lm);
            }
            else if (f.FieldType == typeof(int)) f.SetValue(o, value);
            else return false;
            return true;
        }
        catch { return false; }
    }
}
