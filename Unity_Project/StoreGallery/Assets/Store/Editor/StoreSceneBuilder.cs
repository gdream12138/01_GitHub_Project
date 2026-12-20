// CS423 便利店场景自动搭建
// 打开工程后会自动执行一次：配材质 → 生成灯光 → 生成场景 → 设为启动场景
// 需要重跑时用菜单 Tools/CS423/重建便利店场景
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class StoreSceneBuilder
{
    const string Root = "Assets/Store";
    const string FbxPath = Root + "/Models/SM_Store_WithProducts.fbx";
    const string TexPath = Root + "/Textures/labels_atlas_24.png";
    const string MatDir = Root + "/Materials";
    const string ScenePath = Root + "/Scenes/Store.unity";
    const string Marker = Root + "/.setup_done";

    static int attempts;

    static StoreSceneBuilder()
    {
        EditorApplication.delayCall += TryBuild;
    }

    [MenuItem("Tools/CS423/重建便利店场景")]
    public static void Rebuild()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        AssetDatabase.Refresh();
        try { Build(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 搭建失败: " + e); }
    }

    static void TryBuild()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Retry(); return; }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath) == null) { Retry(); return; }
        try
        {
            Build();
            File.WriteAllText(Marker, "v1");
            AssetDatabase.Refresh();
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 自动搭建失败: " + e);
        }
    }

    static void Retry()
    {
        if (++attempts > 200)
        {
            Debug.LogWarning("[CS423] 自动搭建超时。请用菜单 Tools/CS423/重建便利店场景 手动执行。");
            return;
        }
        EditorApplication.delayCall += TryBuild;
    }

    static void Build()
    {
        ConfigureTexture();
        Material label = MakeLabelMaterial();
        Material metal = MakeMetalMaterial();
        Material plastic = MakePlasticMaterial();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var store = (GameObject)Object.Instantiate(fbx);
        store.name = "Store";

        // Blender 以米建模，正常情况下 1 unit = 1 m；若被当成厘米导入则缩回来
        Bounds b = ComputeBounds(store);
        if (b.size.x > 60f) store.transform.localScale = Vector3.one * 0.01f;
        else if (b.size.x < 1f && b.size.x > 0.0001f) store.transform.localScale = Vector3.one * 100f;

        FixMaterials(store, label, metal, plastic);

        SetupCamera();
        SetupLights();
        SetupEnvironment();

        if (!AssetDatabase.IsValidFolder(Root + "/Scenes")) AssetDatabase.CreateFolder(Root, "Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        Debug.Log("[CS423] 场景已生成: " + ScenePath + "，模型尺寸 " + b.size.ToString("F2"));
    }

    static Bounds ComputeBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static void ConfigureTexture()
    {
        var ti = AssetImporter.GetAtPath(TexPath) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = true;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.mipmapEnabled = true;
        ti.SaveAndReimport();
    }

    static Material LoadOrCreate(string name, Color color, float metallic, float smoothness, Texture tex)
    {
        string path = MatDir + "/" + name + ".mat";
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (shader != null)
        {
            mat.shader = shader;
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (tex != null) mat.SetTexture("_BaseMap", tex);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material MakeLabelMaterial()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture>(TexPath);
        return LoadOrCreate("M_Label", Color.white, 0f, 0.35f, tex);
    }

    static Material MakeMetalMaterial()
    {
        return LoadOrCreate("M_Metal", new Color(0.78f, 0.79f, 0.80f), 0.85f, 0.6f, null);
    }

    static Material MakePlasticMaterial()
    {
        return LoadOrCreate("M_Plastic", new Color(0.93f, 0.94f, 0.95f), 0f, 0.4f, null);
    }

    static void FixMaterials(GameObject root, Material label, Material metal, Material plastic)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name : string.Empty;
                Material target = n.Contains("Label") ? label : (n.Contains("Metal") ? metal : plastic);
                if (mats[i] != target) { mats[i] = target; changed = true; }
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    static void SetupCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(-0.9f, 1.62f, -2.48f);   // 门口，朝店内
        go.transform.rotation = Quaternion.identity;
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 60f;
        cam.fieldOfView = 60f;
        go.AddComponent<AudioListener>();
    }

    static void SetupLights()
    {
        // 与 Blender 里 4 组天花灯盘对位：Blender(x, y) -> Unity(x, 2.66, -y)
        Vector2[] panels = { new Vector2(-2.0f, -1.4f), new Vector2(2.0f, -1.4f),
                             new Vector2(-2.0f, 1.4f), new Vector2(2.0f, 1.4f) };
        for (int i = 0; i < panels.Length; i++)
        {
            var go = new GameObject("Light_Panel_" + (i + 1).ToString("00"));
            go.transform.position = new Vector3(panels[i].x, 2.66f, -panels[i].y);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 5.5f;
            l.intensity = 2.2f;
            l.color = new Color(1f, 0.96f, 0.90f);
            l.shadows = LightShadows.None;   // Quest 上点光阴影太贵，先关掉
        }
    }

    static void SetupEnvironment()
    {
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.43f, 0.46f);
    }
}
