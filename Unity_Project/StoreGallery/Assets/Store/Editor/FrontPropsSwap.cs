// CS423 便利店 —— 门口篮筐堆接入
// 用 Blender 导出的 SM_FrontProps.fbx（4 个叠放的手篮）替换门口那个方块篮筐
// 打开工程后自动执行一次；需要重跑用菜单 Tools/CS423/替换门口篮筐
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FrontPropsSwap
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_frontprops";
    const string FbxPath = "Assets/Store/Models/SM_FrontProps.fbx";
    const string MatDir = "Assets/Store/Materials";
    const string RootName = "Store_FrontProps_Set";
    const int SolidLayer = 11;

    static int attempts;
    static readonly Dictionary<string, Material> Map = new Dictionary<string, Material>();

    static FrontPropsSwap()
    {
        EditorApplication.delayCall += TryRun;
    }

    [MenuItem("Tools/CS423/替换门口篮筐")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 篮筐替换失败: " + e); }
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Retry(); return; }
        if (SceneManager.GetActiveScene().path != ScenePath) { Retry(); return; }

        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 篮筐替换出错: " + e);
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

        BuildMaterialTable();

        // 清掉旧的方块篮筐 + 之前那个开口篮子 + 上次生成的整组
        foreach (var n in new[] { "SM_Basket_Stack", "SM_ShoppingBasket", RootName })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (prefab == null)
        {
            Debug.Log("[CS423] " + FbxPath + " 还没导入完，稍后重试");
            Retry();
            return;
        }

        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        root.name = RootName;
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // 尺寸自检（Blender 以米建模）
        var b = new Bounds(Vector3.zero, Vector3.zero);
        bool first = true;
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        if (b.size.x > 60f) root.transform.localScale = Vector3.one * 0.01f;
        else if (b.size.x < 0.05f && b.size.x > 0.0001f) root.transform.localScale = Vector3.one * 100f;

        // 材质 remap
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                var target = Lookup(mats[i].name);
                if (target != null && mats[i] != target) { mats[i] = target; changed = true; }
            }
            if (changed) r.sharedMaterials = mats;
        }

        // 整堆放 Solid 层：挡住人不挡射线（和货架一致）
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = SolidLayer;

        // 根上加一个整体碰撞盒
        var col = root.GetComponent<BoxCollider>();
        if (col == null) col = root.AddComponent<BoxCollider>();
        b = new Bounds(Vector3.zero, Vector3.zero);
        first = true;
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        col.center = root.transform.InverseTransformPoint(b.center);
        col.size = root.transform.InverseTransformVector(b.size);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 门口篮筐堆替换完成：" + root.transform.childCount + " 件，位置 "
                  + b.center.ToString("F2") + " 尺寸 " + b.size.ToString("F2"));
    }

    static Material Lookup(string name)
    {
        foreach (var kv in Map)
            if (name.StartsWith(kv.Key)) return kv.Value;
        return null;
    }

    static void BuildMaterialTable()
    {
        Map.Clear();
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Store", "Materials");

        Mat("M_Basket",      0.20f, 0.35f, 0.55f, 0.00f, 0.55f);
        Mat("M_Basket_Dark", 0.13f, 0.24f, 0.40f, 0.00f, 0.50f);

        AssetDatabase.SaveAssets();
    }

    static void Mat(string name, float r, float g, float b, float metallic, float smoothness)
    {
        string path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) { Debug.LogError("[CS423] 找不到 URP Lit 着色器"); return; }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", new Color(r, g, b, 1f));
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        Map[name] = mat;
    }
}
