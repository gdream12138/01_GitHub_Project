// CS423 —— 把机甲摆件放到收银台台面上
// 一次性脚本：marker 存在则跳过；同名对象已存在则替换（可重复跑）
// 位置/朝向/缩放全部按“收银台台面板的 renderer bounds”自动计算，不写死坐标
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MechPlaceBuild
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string FbxPath = "Assets/Store/Models/Mech/SM_Mech.fbx";
    const string Marker = "Assets/Store/.mech_place_v1";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const string Report = @"D:\CS423期末项目资源\06_Preview\mech_place.txt";
    const string ObjName = "PROP_Mech_Ornament";
    const float TargetHeight = 0.24f;   // 成品高度：24 cm 桌面摆件

    static double deadline;

    static MechPlaceBuild()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 7200.0;
        EditorApplication.update += Poll;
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
        if (!File.Exists(FbxPath)) return;

        EditorApplication.update -= Poll;
        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (System.Exception e)
        {
            File.WriteAllText(Report, "FAILED\n" + e);
            Debug.LogError("[MECH] 摆放失败: " + e);
        }
    }

    [MenuItem("Tools/CS423/摆放机甲摆件")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        if (File.Exists(Report)) File.Delete(Report);
        Run();
    }

    static void Run()
    {
        var sb = new StringBuilder();
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

        // 1) 导入 FBX（同步）
        AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceSynchronousImport);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (prefab == null) throw new System.Exception("FBX 导入后读不到预制体: " + FbxPath);
        sb.AppendLine("预制体 = " + prefab.name + "，子物体 " + prefab.transform.childCount);

        // 2) 打开便利店场景（叠加方式，不动用户当前打开的场景）
        Scene store;
        bool ownScene = false;
        if (SceneManager.GetActiveScene().path == ScenePath) store = SceneManager.GetActiveScene();
        else
        {
            store = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ownScene = true;
        }
        SceneManager.SetActiveScene(store);

        // 3) 找收银台台面
        Transform top = FindByName(store, "SM_Counter_Top");
        if (top == null) throw new System.Exception("场景里找不到 SM_Counter_Top");
        var topR = top.GetComponent<Renderer>();
        Bounds tb = topR != null ? topR.bounds : new Bounds(top.position, Vector3.one * 0.7f);
        sb.AppendLine(string.Format("台面 bounds: center=({0:F2},{1:F2},{2:F2}) size=({3:F2},{4:F2},{5:F2}) topY={6:F3}",
            tb.center.x, tb.center.y, tb.center.z, tb.size.x, tb.size.y, tb.size.z, tb.max.y));

        // 4) 清掉旧实例
        foreach (var old in store.GetRootGameObjects())
        {
            var t = FindByNameIn(old.transform, ObjName);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        // 5) 实例化
        // 注意：FBX 根节点自带 -90°X 的坐标轴转换，绝对不能改模型的 rotation，
        // 否则模型会躺下。这里挂一个空父节点，只动父节点。
        var model = (GameObject)Object.Instantiate(prefab, store);
        SceneManager.MoveGameObjectToScene(model, store);
        model.name = "Mech_Model";
        model.SetActive(true);

        var pivot = new GameObject(ObjName);
        SceneManager.MoveGameObjectToScene(pivot, store);
        pivot.transform.position = Vector3.zero;
        pivot.transform.rotation = Quaternion.identity;
        pivot.transform.localScale = Vector3.one;
        model.transform.SetParent(pivot.transform, true);   // 保留世界变换

        ApplyUnityMaterials(model, sb);
        sb.AppendLine("子物体数 = " + model.transform.childCount);
        var rends = model.GetComponentsInChildren<Renderer>();
        Bounds b = WorldBounds(model);
        if (rends.Length == 0) throw new System.Exception("摆件无 renderer");

        float s = TargetHeight / b.size.y;
        pivot.transform.localScale = Vector3.one * s;

        // 6) 定朝向：正面朝向顾客侧
        Vector3 customerSide = new Vector3(1.60f, 0f, -0.55f);
        Vector3 flatCenter = new Vector3(tb.center.x, 0f, tb.center.z);
        Vector3 forward = flatCenter - new Vector3(customerSide.x, 0f, customerSide.z);
        if (forward.sqrMagnitude < 0.01f) forward = new Vector3(-1f, 0f, 0f);
        forward.y = 0f;
        forward.Normalize();
        // 实测：客户侧截图里看到的是背包散热口（背面），说明该模型的正面是本地 +Z，
        // 所以要让正面朝顾客，需要取 -forward（转 180°）
        pivot.transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);

        // 7) 落点：台面靠近顾客一侧的边缘 + 台面末端角落（用户截图指的位置），
        //    从末端往里扫，取第一个不与已有摆件重叠的点
        Physics.SyncTransforms();
        Bounds b2 = WorldBounds(model);
        float topY = tb.max.y;
        var props = new List<Bounds>();
        var propLog = new StringBuilder();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null || r.gameObject == null) continue;
            string nm = r.gameObject.name;
            if (nm.StartsWith("SM_Mech") || nm.Contains("PROP_Mech")) continue;
            if (nm.StartsWith("SM_Counter_")) continue;
            var rb = r.bounds;
            if (rb.size.magnitude < 0.001f) continue;
            if (rb.min.y < topY - 0.03f || rb.min.y > topY + 0.10f) continue;
            if (rb.max.x < tb.min.x - 0.05f || rb.min.x > tb.max.x + 0.05f) continue;
            if (rb.max.z < tb.min.z - 0.05f || rb.min.z > tb.max.z + 0.05f) continue;
            props.Add(rb);
            propLog.AppendLine(string.Format("   台面物件 {0}: z={1:F2}..{2:F2} x={3:F2}..{4:F2} 顶={5:F3}",
                nm, rb.min.z, rb.max.z, rb.min.x, rb.max.x, rb.max.y));
        }

        float tx = tb.max.x - 0.17f;      // 靠顾客侧边缘
        float halfSpan = 0.13f;           // 机甲半占地 + 余量
        float tz = float.NaN;
        for (float c = tb.max.z - 0.22f; c >= tb.min.z + 0.30f; c -= 0.02f)
        {
            bool ok = true;
            foreach (var pb in props)
            {
                if (pb.max.x < tx - halfSpan || pb.min.x > tx + halfSpan) continue;
                if (pb.max.z < c - halfSpan || pb.min.z > c + halfSpan) continue;
                ok = false; break;
            }
            if (ok) { tz = c; break; }
        }
        if (float.IsNaN(tz)) tz = tb.max.z - 0.22f;

        sb.AppendLine("台面物件占用（扫描）：");
        sb.Append(propLog);
        sb.AppendLine(string.Format("选定角落落点：x={0:F3} z={1:F3}", tx, tz));

        pivot.transform.position += new Vector3(tx - b2.center.x, 0f, tz - b2.center.z)
                                  + Vector3.up * (tb.max.y - b2.min.y);

        Vector3 pos = pivot.transform.position;
        sb.AppendLine(string.Format("缩放 = {0:F2} 倍（原始高 {1:F3} m -> {2:F2} m）", s, b.size.y, TargetHeight));
        sb.AppendLine(string.Format("落点 = ({0:F3}, {1:F3}, {2:F3})", pos.x, pos.y, pos.z));
        sb.AppendLine(string.Format("朝向 = {0:F1}°（Y 轴）", pivot.transform.eulerAngles.y));
        sb.AppendLine(string.Format("占地 = {0:F2} x {1:F2} m", b.size.x * s, b.size.z * s));
        sb.AppendLine("渲染器数 = " + rends.Length);
        Physics.SyncTransforms();
        Bounds b3 = WorldBounds(model);
        sb.AppendLine(string.Format("摆放后世界 bounds: center=({0:F2},{1:F2},{2:F2}) size=({3:F2},{4:F2},{5:F2}) minY={6:F3}",
            b3.center.x, b3.center.y, b3.center.z, b3.size.x, b3.size.y, b3.size.z, b3.min.y));
        sb.AppendLine("pivot active = " + pivot.activeInHierarchy + "  model active = " + model.activeInHierarchy);
        foreach (var r in rends)
        {
            sb.AppendLine(string.Format("   {0}: enabled={1} active={2} mat={3} boundsY={4:F3}..{5:F3}",
                r.gameObject.name, r.enabled, r.gameObject.activeInHierarchy,
                r.sharedMaterial != null ? r.sharedMaterial.name : "null",
                r.bounds.min.y, r.bounds.max.y));
        }

        // 8) 保存场景
        EditorSceneManager.MarkSceneDirty(store);
        EditorSceneManager.SaveScene(store);

        // 9) 截图
        Vector3 center = pos + Vector3.up * (TargetHeight * 0.5f);
        Shoot("mech_counter_01_近景.png", center - forward * 0.85f + Vector3.up * 1.42f, center, 38f);
        Shoot("mech_counter_02_中景.png", center - forward * 1.90f + Vector3.up * 1.55f, center + Vector3.up * 0.05f, 40f);
        Shoot("mech_counter_03_俯视.png", center - forward * 0.55f + Vector3.up * 1.95f, center, 42f);
        Shoot("mech_counter_04_远景.png", center - forward * 2.80f + Vector3.up * 1.85f, center, 45f);
        Shoot("mech_counter_05_顾客视角.png", center - forward * 1.10f + Vector3.up * 0.60f, center, 40f);
        sb.AppendLine("截图: mech_counter_01..05");

        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[MECH] 摆放完成\n" + sb);

        if (ownScene)
        {
            EditorSceneManager.CloseScene(store, true);
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath("Assets/Gallery/Scenes/SampleScene.unity"));
        }
    }

    // 机甲专用材质（Blender 里的噪波渐变无法随 FBX 过来，这里用等价的分色金属材质）
    static void ApplyUnityMaterials(GameObject go, StringBuilder sb)
    {
        string dir = "Assets/Store/Materials/Mech";
        if (!AssetDatabase.IsValidFolder(dir))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Store/Materials"))
                AssetDatabase.CreateFolder("Assets/Store", "Materials");
            AssetDatabase.CreateFolder("Assets/Store/Materials", "Mech");
        }

        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        bool urp = sh != null && sh.name.Contains("Universal");

        var table = new (string name, Color col, float metal, float smooth, Color emis)[]
        {
            ("SM_Mech_Armor",      new Color(0.105f, 0.090f, 0.380f), 0.80f, 0.62f, Color.black),
            ("SM_Mech_ArmorLight", new Color(0.140f, 0.165f, 0.560f), 0.75f, 0.70f, Color.black),
            ("SM_Mech_Dark",       new Color(0.050f, 0.052f, 0.058f), 0.40f, 0.45f, Color.black),
            ("SM_Mech_Steel",      new Color(0.420f, 0.440f, 0.480f), 0.95f, 0.60f, Color.black),
            ("SM_Mech_Gold",       new Color(0.520f, 0.370f, 0.100f), 0.90f, 0.60f, Color.black),
            ("SM_Mech_Base",       new Color(0.050f, 0.050f, 0.060f), 0.45f, 0.45f, Color.black),
            ("SM_Mech_Glow",       new Color(0.100f, 0.640f, 0.900f), 0.00f, 0.55f, new Color(0.10f, 0.80f, 1.00f)),
        };

        var mats = new System.Collections.Generic.Dictionary<string, Material>();
        foreach (var t in table)
        {
            string path = dir + "/" + t.name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            if (urp)
            {
                m.SetColor("_BaseColor", t.col);
                m.SetFloat("_Metallic", t.metal);
                m.SetFloat("_Smoothness", t.smooth);
                if (t.emis != Color.black)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", t.emis * 2f);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
            }
            else
            {
                m.SetColor("_Color", t.col);
                m.SetFloat("_Metallic", t.metal);
                m.SetFloat("_Glossiness", t.smooth);
            }
            EditorUtility.SetDirty(m);
            mats[t.name] = m;
        }
        AssetDatabase.SaveAssets();

        int hit = 0;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            string key = r.gameObject.name;
            Material m2;
            if (mats.TryGetValue(key, out m2)) { r.sharedMaterial = m2; hit++; }
        }
        sb.AppendLine("材质映射命中 " + hit + " 个 renderer（shader=" + sh.name + "）");
    }

    static Bounds WorldBounds(GameObject go)
    {
        bool has = false;
        Bounds b = default;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static Transform FindByName(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var t = FindByNameIn(root.transform, name);
            if (t != null) return t;
        }
        return null;
    }

    static Transform FindByNameIn(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindByNameIn(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static void Shoot(string file, Vector3 pos, Vector3 target, float vfov)
    {
        const int W = 1600, H = 1000;
        var go = new GameObject("ShotCam_Temp");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(target);
        cam.fieldOfView = vfov;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 1f);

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
