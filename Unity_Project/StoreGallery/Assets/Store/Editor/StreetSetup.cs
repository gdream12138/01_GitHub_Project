// CS423 —— 门外街区接入
// v2：街道两侧加入邻店门面（146 构件 / 1752 三角面），重跑以刷新实例与材质
// 1) 实例化 SM_Street.fbx，命名 Store_Street_Set（注意场景整体是 X 镜像：Blender(x,y,z) -> Unity(-x, z, -y)）
// 2) 按材质名建 URP Lit 材质并 remap
// 3) 给店铺外墙补 BoxCollider（防止穿墙掉出场景）
// 4) 建三段地面碰撞 + TeleportationArea（门前人行道 / 路面 / 对面人行道）
// 5) 街道四周空气墙，防止走出街区边界掉落
// 6) 加平行光 + 天空盒，把室外亮起来
// 7) 拍三张验证图
// 菜单 Tools/CS423/接入门外街区
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

[InitializeOnLoad]
public static class StreetSetup
{
    const string Root = "Assets/Store";
    const string ScenePath = Root + "/Scenes/Store.unity";
    const string Marker = Root + "/.vr_street";
    const string MatDir = Root + "/Materials";
    const string FbxPath = Root + "/Models/SM_Street.fbx";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;

    static double deadline;
    static int attempts;
    static int skipped;

    // Blender 常量（单位 m）
    const float STREET_HALF_X = 18.9f;   // 街道两端封口
    const float WALK_FRONT_Y0 = 3.15f, WALK_FRONT_Y1 = 4.65f;   // 门前人行道
    const float ROAD_Y0 = 4.77f, ROAD_Y1 = 11.20f;              // 路面
    const float WALK_OPP_Y0 = 11.32f, WALK_OPP_Y1 = 12.80f;     // 对面人行道
    const float ROAD_TOP = -0.145f;                             // 路面比人行道低 14.5 cm
    const float DOOR_X0 = -1.8f, DOOR_X1 = 0.0f;                 // Blender 门洞 x 范围

    static StreetSetup()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 900.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/接入门外街区")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 街区接入失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker))
        {
            EditorApplication.update -= Poll;
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (prefab == null)
        {
            if (++skipped > 900) { Debug.LogWarning("[CS423] 等不到 SM_Street.fbx 导入，退出"); EditorApplication.update -= Poll; }
            return;
        }

        if (++attempts < 1) return;

        EditorApplication.update -= Poll;
        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 街区接入出错: " + e);
        }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();

        // ---------- 1) 实例化街区模型 ----------
        var old = GameObject.Find("Store_Street_Set");
        if (old != null) Object.DestroyImmediate(old);

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx, scene);
        go.name = "Store_Street_Set";
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        int count = go.GetComponentsInChildren<Transform>(true).Length - 1;
        Debug.Log("[CS423] 街区模型已实例化，构件 " + count + " 个");

        // ---------- 2) 材质 remap 到 URP Lit ----------
        int remapped = RemapMaterials(go);
        Debug.Log("[CS423] 街区材质 remap: " + remapped + " 个");

        // ---------- 3) 店铺外墙碰撞 ----------
        int walls = AddWallColliders();
        Debug.Log("[CS423] 店铺外墙碰撞体: " + walls + " 个");

        // ---------- 4) 地面 + 传送区域 ----------
        BuildWalkAreas(scene);
        Debug.Log("[CS423] 地面碰撞与 TeleportationArea 已建");

        // ---------- 5) 空气墙 ----------
        BuildAirWalls(scene);
        Debug.Log("[CS423] 街区边界空气墙已建");

        // ---------- 6) 室外光照 ----------
        SetupOutdoorLight(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        // ---------- 7) 拍照验证 ----------
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
        // 街上回望店铺：Blender(-1.2,9.6,1.58)->(-1.0,3.0,1.20)  =>  Unity(1.2,1.58,-9.6) -> (1.0,1.20,-3.0)
        Shoot("unity_street_01_街上回望店铺.png", new Vector3(1.2f, 1.58f, -9.6f), new Vector3(1.0f, 1.20f, -3.0f), 42f);
        // 斜看门面：Blender(-8.5,5.2,1.66)->(0.6,3.0,1.35) => Unity(8.5,1.66,-5.2) -> (-0.6,1.35,-3.0)
        Shoot("unity_street_02_斜看门面.png", new Vector3(8.5f, 1.66f, -5.2f), new Vector3(-0.6f, 1.35f, -3.0f), 44f);
        // 街区俯视：Blender(2.0,1.5,17.0)->(-1.0,7.5,0.0) => Unity(-2.0,17.0,-1.5) -> (1.0,0.0,-7.5)
        Shoot("unity_street_03_街区俯视.png", new Vector3(-2.0f, 17.0f, -1.5f), new Vector3(1.0f, 0.0f, -7.5f), 44f);

        Debug.Log("[CS423] 门外街区接入完成");
    }

    // ---------------------------------------------------------------- 材质

    static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color>
    {
        { "M_Street_Pavement", new Color(0.42f, 0.41f, 0.40f) },
        { "M_Street_Asphalt",  new Color(0.105f, 0.105f, 0.115f) },
        { "M_Street_Curb",     new Color(0.58f, 0.57f, 0.55f) },
        { "M_Street_Mark",     new Color(0.82f, 0.82f, 0.78f) },
        { "M_Block_Wall",      new Color(0.56f, 0.54f, 0.51f) },
        { "M_Block_Dark",      new Color(0.14f, 0.14f, 0.16f) },
        { "M_Facade_Frame",    new Color(0.20f, 0.21f, 0.23f) },
        { "M_Facade_Awning",   new Color(0.32f, 0.10f, 0.12f) },
    };

    static int RemapMaterials(GameObject root)
    {
        if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogWarning("[CS423] 找不到 URP Lit shader");
            return 0;
        }

        int n = 0;
        foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = rend.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var src = mats[i];
                if (src == null) continue;
                string baseName = src.name.Split(' ')[0];   // FBX 导入常带 " (Material)" 尾巴
                var mat = LoadOrCreate(shader, baseName, src);
                if (mat != null) mats[i] = mat;
            }
            rend.sharedMaterials = mats;
            n++;
        }
        AssetDatabase.SaveAssets();
        return n;
    }

    static Material LoadOrCreate(Shader shader, string name, Material src)
    {
        string path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(shader);
        mat.name = name;

        Color c;
        if (Palette.TryGetValue(name, out c))
        {
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Metallic", name.Contains("Curb") ? 0.10f : 0f);
            mat.SetFloat("_Smoothness", name.Contains("Asphalt") ? 0.34f : 0.22f);
        }
        else if (name.Contains("Glass"))
        {
            // 与 Blender 预览一致：浅灰蓝反光，不是黑镜
            mat.SetColor("_BaseColor", new Color(0.30f, 0.36f, 0.42f));
            mat.SetFloat("_Metallic", 0.20f);
            mat.SetFloat("_Smoothness", 0.74f);
        }
        else if (name.Contains("Logo"))
        {
            mat.SetColor("_BaseColor", new Color(0.02f, 0.30f, 0.28f));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.60f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.05f * 1.6f, 0.55f * 1.6f, 0.50f * 1.6f, 1f));
        }
        else if (name.Contains("Sign"))
        {
            mat.SetColor("_BaseColor", new Color(0.90f, 0.93f, 0.95f));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.50f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.70f * 1.05f, 0.84f * 1.05f, 1.00f * 1.05f, 1f));
        }
        else
        {
            mat.SetColor("_BaseColor", src != null ? src.color : Color.gray);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.20f);
        }

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ---------------------------------------------------------------- 碰撞

    static int AddWallColliders()
    {
        int n = 0;
        var store = GameObject.Find("Store");
        if (store == null)
        {
            Debug.LogWarning("[CS423] 场景里找不到 Store 根节点，改用全场景搜索墙件");
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("SM_Wall_") && AddBox(t.gameObject)) n++;
            return n;
        }

        foreach (var t in store.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("SM_Wall_")) continue;
            if (AddBox(t.gameObject)) n++;
        }
        return n;
    }

    static bool AddBox(GameObject go)
    {
        if (go.GetComponent<Collider>() != null) return false;
        var rend = go.GetComponent<Renderer>();
        var box = go.AddComponent<BoxCollider>();
        if (rend != null)
        {
            box.center = rend.localBounds.center;
            box.size = rend.localBounds.size;
        }
        return true;
    }

    static void BuildWalkAreas(Scene scene)
    {
        // Blender y -> Unity z = -y
        WalkArea(scene, "Street_WalkArea_Front", 0f, -WALK_FRONT_Y0, 0f, -WALK_FRONT_Y1, 0f);
        WalkArea(scene, "Street_WalkArea_Road", ROAD_TOP, -ROAD_Y0, ROAD_TOP, -ROAD_Y1, ROAD_TOP);
        WalkArea(scene, "Street_WalkArea_Opp", 0f, -WALK_OPP_Y0, 0f, -WALK_OPP_Y1, 0f);
    }

    // zA/zB 是两个边界（Unity z），top 是地面顶面高度
    static void WalkArea(Scene scene, string name, float topA, float zA, float topB, float zB, float top)
    {
        var existing = GameObject.Find(name);
        if (existing != null) Object.DestroyImmediate(existing);

        var go = new GameObject(name);
        if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = Vector3.zero;

        float zMin = Mathf.Min(zA, zB), zMax = Mathf.Max(zA, zB);
        float thick = 0.6f;
        var bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, top - thick * 0.5f, (zMin + zMax) * 0.5f);
        bc.size = new Vector3(STREET_HALF_X * 2f, thick, zMax - zMin);

        go.AddComponent<TeleportationArea>();
    }

    static void BuildAirWalls(Scene scene)
    {
        // 街道两端（Blender x ±18.9）
        AirWall(scene, "Street_AirWall_W", -STREET_HALF_X, -8.0f, 0.20f, 11.0f);
        AirWall(scene, "Street_AirWall_E", STREET_HALF_X, -8.0f, 0.20f, 11.0f);
        // 对面建筑立面（Blender y 12.80）
        AirWall(scene, "Street_AirWall_Opp", 0f, -WALK_OPP_Y1, STREET_HALF_X * 2f, 0.20f);
        // 店铺立面两侧（门洞以外）：Blender x -18.9~-1.8 与 0~18.9 => Unity x 1.8~18.9 与 -18.9~0
        float doorU0 = -DOOR_X1, doorU1 = -DOOR_X0;   // Unity 门洞 x 范围 = 0 ~ 1.8
        AirWallSeg(scene, "Street_AirWall_ShopL", -STREET_HALF_X, doorU0, -3.12f);
        AirWallSeg(scene, "Street_AirWall_ShopR", doorU1, STREET_HALF_X, -3.12f);
    }

    static void AirWall(Scene scene, string name, float x, float z, float sx, float sz)
    {
        var existing = GameObject.Find(name);
        if (existing != null) Object.DestroyImmediate(existing);
        var go = new GameObject(name);
        if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3(x, 0f, z);
        var bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 1.5f, 0f);
        bc.size = new Vector3(sx, 3.0f, sz);
        // 只有碰撞体、没有 Renderer，所以不可见；必须保持 active 才能挡住玩家
    }

    static void AirWallSeg(Scene scene, string name, float x0, float x1, float z)
    {
        var existing = GameObject.Find(name);
        if (existing != null) Object.DestroyImmediate(existing);
        var go = new GameObject(name);
        if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3((x0 + x1) * 0.5f, 0f, z);
        var bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 1.5f, 0f);
        bc.size = new Vector3(Mathf.Abs(x1 - x0), 3.0f, 0.20f);
        // 同样只做碰撞，保持 active
    }

    // ---------------------------------------------------------------- 光照

    static void SetupOutdoorLight(Scene scene)
    {
        if (GameObject.Find("LGT_Sun") == null)
        {
            var go = new GameObject("LGT_Sun");
            if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(0f, 8f, -6f);
            go.transform.rotation = Quaternion.Euler(52f, 28f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.00f, 0.96f, 0.90f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.55f;
            Debug.Log("[CS423] 已加平行光 LGT_Sun");
        }

        // 天空盒
        var sky = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Skybox_Street.mat");
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.name = "M_Skybox_Street";
            sky.SetColor("_SkyTint", new Color(0.52f, 0.64f, 0.82f));
            sky.SetFloat("_AtmosphereThickness", 0.85f);
            sky.SetFloat("_Exposure", 1.15f);
            sky.SetColor("_GroundColor", new Color(0.38f, 0.38f, 0.40f));
            AssetDatabase.CreateAsset(sky, MatDir + "/M_Skybox_Street.mat");
        }
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.10f;
        RenderSettings.fog = false;

        var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (var c in cam)
        {
            c.clearFlags = CameraClearFlags.Skybox;
            c.farClipPlane = Mathf.Max(c.farClipPlane, 80f);
        }
        Debug.Log("[CS423] 室外天空盒与环境光已设置");
    }

    // ---------------------------------------------------------------- 拍图

    static void Shoot(string file, Vector3 pos, Vector3 target, float vfov)
    {
        var go = new GameObject("ShotCam_Temp");
        SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(target);
        cam.fieldOfView = vfov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 90f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.cullingMask = ~0;

        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;

        File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
    }
}
