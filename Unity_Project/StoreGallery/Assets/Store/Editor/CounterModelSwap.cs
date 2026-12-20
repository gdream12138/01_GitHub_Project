// CS423 便利店 —— 精修收银台接入
// 用 Blender 导出的 SM_Counter_WithExtras.fbx 替换场景里那两个方块柜台/收银机
// 打开工程后自动执行一次；需要重跑用菜单 Tools/CS423/替换收银台模型
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class CounterModelSwap
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_counter";
    const string FbxPath = "Assets/Store/Models/SM_Counter_WithExtras.fbx";
    const string MatDir = "Assets/Store/Materials";
    const string RootName = "Store_Counter_Set";
    const string InteractName = "Checkout_Interact";

    static int attempts;
    static readonly Dictionary<string, Material> Map = new Dictionary<string, Material>();

    static CounterModelSwap()
    {
        EditorApplication.delayCall += TryRun;
    }

    [MenuItem("Tools/CS423/替换收银台模型")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 收银台替换失败: " + e); }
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
            Debug.LogError("[CS423] 收银台替换出错: " + e);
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

        // 1) 材质
        BuildMaterialTable();

        // 2) 清掉旧的方块柜台 / 收银机，以及上次生成的整组
        foreach (var n in new[] { "SM_Counter", "SM_Register", RootName })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        // 3) 实例化新模型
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

        // Blender 以米建模，正常情况下 1 unit = 1 m；若被当成厘米导入则缩回来
        var b = new Bounds(Vector3.zero, Vector3.zero);
        bool first = true;
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        if (b.size.x > 60f) root.transform.localScale = Vector3.one * 0.01f;
        else if (b.size.x < 1f && b.size.x > 0.0001f) root.transform.localScale = Vector3.one * 100f;

        // 4) 材质 remap
        var seen = new List<string>();
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string n = mats[i].name;
                if (!seen.Contains(n)) seen.Add(n);
                var target = Lookup(n);
                if (target != null && mats[i] != target) { mats[i] = target; changed = true; }
            }
            if (changed) r.sharedMaterials = mats;
        }
        Debug.Log("[CS423] 收银台材质名: " + string.Join(", ", seen.ToArray()));

        // 5) 柜体加碰撞体，让手柄射线打到柜台会被挡住（之前能直接穿过去）
        AddCollider(root, "SM_Counter_Body");
        AddCollider(root, "SM_Counter_Top");
        AddCollider(root, "SM_Counter_Kick");

        // 6) 结账交互点：包住 POS 屏的不可见方块
        var oldHit = GameObject.Find(InteractName);
        if (oldHit != null) Object.DestroyImmediate(oldHit);
        var hit = new GameObject(InteractName);
        SceneManager.MoveGameObjectToScene(hit, scene);
        hit.transform.position = new Vector3(-2.85f, 1.14f, -2.18f);
        var box = hit.AddComponent<BoxCollider>();
        box.size = new Vector3(0.20f, 0.36f, 0.44f);
        hit.AddComponent<XRSimpleInteractable>();
        hit.AddComponent<CheckoutRegister>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 收银台模型替换完成：构件 " + root.transform.childCount + " 件，交互点 " + InteractName);
    }

    static void AddCollider(GameObject root, string objName)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != objName) continue;
            var r = t.GetComponent<Renderer>();
            if (r == null) continue;
            var col = t.GetComponent<BoxCollider>();
            if (col == null) col = t.gameObject.AddComponent<BoxCollider>();
            col.center = r.localBounds.center;
            col.size = r.localBounds.size;
        }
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

        Mat("M_Counter_Body",    0.72f, 0.70f, 0.66f, 0.00f, 0.55f);
        Mat("M_Counter_Shadow",  0.05f, 0.05f, 0.06f, 0.00f, 0.40f);
        Mat("M_Counter_Top",     0.055f, 0.060f, 0.075f, 0.05f, 0.66f);
        Mat("M_Counter_Accent",  0.02f, 0.26f, 0.24f, 0.00f, 0.60f);
        Mat("M_Counter_Inset",   0.62f, 0.60f, 0.57f, 0.00f, 0.30f);
        Mat("M_Counter_Wood",    0.26f, 0.13f, 0.07f, 0.00f, 0.55f);
        Mat("M_POS_Device",      0.035f, 0.038f, 0.045f, 0.35f, 0.72f);
        Mat("M_POS_Key",         0.16f, 0.17f, 0.18f, 0.00f, 0.50f);

        Mat("M_POS_Screen",      0.02f, 0.04f, 0.08f, 0.00f, 0.90f,
            new Color(0.22f, 0.55f, 1.00f), 3.0f);
        Mat("M_POS_Led",         0.05f, 0.30f, 0.12f, 0.00f, 0.70f,
            new Color(0.20f, 1.00f, 0.40f), 3.0f);
        Mat("M_Counter_SignBox", 0.90f, 0.94f, 1.00f, 0.00f, 0.70f,
            new Color(0.72f, 0.86f, 1.00f), 1.1f);
        Mat("M_POS_Ui",          0.85f, 0.92f, 1.00f, 0.00f, 0.60f,
            new Color(0.80f, 0.92f, 1.00f), 1.4f);

        Mat("M_Bin_Body",        0.155f, 0.165f, 0.185f, 0.00f, 0.56f);
        Mat("M_Bin_Lid",         0.68f, 0.70f, 0.72f, 0.70f, 0.74f);
        Mat("M_Bin_Liner",       0.035f, 0.038f, 0.045f, 0.00f, 0.15f);
        Mat("M_BagRack_Metal",   0.56f, 0.57f, 0.59f, 0.60f, 0.70f);
        Mat("M_Bag_Plastic",     0.92f, 0.93f, 0.945f, 0.00f, 0.32f);
        Mat("M_Bag_Fold",        0.80f, 0.81f, 0.835f, 0.00f, 0.25f);
        Mat("M_GumRack_Body",    0.60f, 0.61f, 0.63f, 0.00f, 0.55f);
        Mat("M_Stool",           0.12f, 0.13f, 0.15f, 0.00f, 0.45f);

        Mat("M_Gum_01", 0.66f, 0.08f, 0.13f, 0.00f, 0.62f);
        Mat("M_Gum_02", 0.08f, 0.36f, 0.66f, 0.00f, 0.62f);
        Mat("M_Gum_03", 0.88f, 0.66f, 0.08f, 0.00f, 0.62f);
        Mat("M_Gum_04", 0.10f, 0.48f, 0.28f, 0.00f, 0.62f);
        Mat("M_Gum_05", 0.80f, 0.30f, 0.08f, 0.00f, 0.62f);
        Mat("M_Gum_06", 0.50f, 0.18f, 0.58f, 0.00f, 0.62f);
        Mat("M_Gum_Lid",   0.960f, 0.960f, 0.955f, 0.00f, 0.30f);
        Mat("M_Gum_Label", 0.965f, 0.965f, 0.955f, 0.00f, 0.44f);
        Mat("M_Gum_Ink",   0.055f, 0.055f, 0.065f, 0.00f, 0.55f);

        AssetDatabase.SaveAssets();
    }

    static void Mat(string name, float r, float g, float b, float metallic, float smoothness)
    {
        Mat(name, r, g, b, metallic, smoothness, Color.black, 0f);
    }

    static void Mat(string name, float r, float g, float b, float metallic, float smoothness,
                    Color emission, float power)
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
        if (power > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(emission.r * power, emission.g * power, emission.b * power, 1f));
        }
        EditorUtility.SetDirty(mat);
        Map[name] = mat;
    }
}
