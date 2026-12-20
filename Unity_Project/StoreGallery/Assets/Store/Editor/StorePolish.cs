// CS423 —— 便利店场景打磨（一次性脚本）
// 做五件事：1) 静态批处理标记  2) 反射探针 + 光照探针  3) URP 性能参数收敛
//            4) 灯光色调（暖白卖场 + 冷光冷柜）  5) 玻璃材质修正
// marker 存在则跳过；也可用菜单 Tools/CS423/便利店场景打磨 手动重跑
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StorePolish
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.store_polish_v1";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const string Report = @"D:\CS423期末项目资源\06_Preview\store_polish.txt";
    const string MatDir = "Assets/Store/Materials";

    static double deadline;

    static StorePolish()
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

        EditorApplication.update -= Poll;
        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (Exception e)
        {
            File.WriteAllText(Report, "FAILED\n" + e);
            Debug.LogError("[POLISH] 失败: " + e);
        }
    }

    [MenuItem("Tools/CS423/便利店场景打磨")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        Run();
    }

    static void Run()
    {
        var sb = new StringBuilder();
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

        Scene store;
        bool ownScene = false;
        if (SceneManager.GetActiveScene().path == ScenePath) store = SceneManager.GetActiveScene();
        else
        {
            store = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ownScene = true;
        }
        SceneManager.SetActiveScene(store);

        Bounds shell = new Bounds(new Vector3(0f, 1.5f, 0f), new Vector3(8f, 3f, 10f));
        Vector3 doorDir = new Vector3(0f, 0f, 1f);
        try
        {
            Step1_StaticFlags(store, sb);
            Step4_Lights(store, sb, out shell, out doorDir);
            Step5_Glass(sb);
            Step2_Probes(store, sb, shell);
            Step3_Urp(sb);
        }
        catch (Exception e)
        {
            sb.AppendLine("!! 中断: " + e);
        }

        EditorSceneManager.MarkSceneDirty(store);
        EditorSceneManager.SaveScene(store);

        try { Shots(store, shell); sb.AppendLine("截图: store_polish_01..04"); }
        catch (Exception e) { sb.AppendLine("截图失败: " + e.Message); }

        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[POLISH] 完成\n" + sb);

        if (ownScene)
        {
            EditorSceneManager.CloseScene(store, true);
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath("Assets/Gallery/Scenes/SampleScene.unity"));
        }
    }

    // ───────────────────────── 1) 静态批处理 ─────────────────────────
    static void Step1_StaticFlags(Scene scene, StringBuilder sb)
    {
        // 只给"建筑级"几何打静态：这些不会在运行时移动，合并后能砍掉大量 draw call
        string[] allow = { "SM_Wall", "SM_Ceiling", "SM_Shelf", "SM_Counter", "SM_Fridge", "SM_LightPanel",
                           "Light_Panel", "SM_Stool", "SM_Bin", "SM_BagRack", "SM_GumRack", "SM_CustDisplay",
                           "SM_Printer", "SM_Facade", "SM_Shop", "SM_Street", "Street_", "SM_Block", "SM_Trim" };
        // 会被脚本移动 / 可交互 / 可抓取的，一律排除
        string[] deny = { "Door", "Drawer", "Basket", "Bag", "Scanner", "CardReader", "Mech", "PROP_",
                          "POS_", "Switch", "Register", "Hit", "Player", "XR" };
        var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;

        int marked = 0, nameSkip = 0, scriptSkip = 0;
        var detail = new Dictionary<string, int>();

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var go = mr.gameObject;
                string nm = go.name;

                bool ok = false;
                for (int i = 0; i < allow.Length; i++) if (nm.StartsWith(allow[i])) { ok = true; break; }
                if (ok) for (int i = 0; i < deny.Length; i++) if (nm.Contains(deny[i])) { ok = false; break; }
                if (!ok) { nameSkip++; continue; }

                if (HasScript(go) || go.GetComponent<Rigidbody>() != null) { scriptSkip++; continue; }

                GameObjectUtility.SetStaticEditorFlags(go, flags);
                marked++;
                string key = nm.Split('_')[0] + "_" + (nm.Split('_').Length > 1 ? nm.Split('_')[1] : "");
                detail[key] = detail.ContainsKey(key) ? detail[key] + 1 : 1;
            }
        }

        sb.AppendLine(string.Format("【1】静态标记：{0} 个（按名字跳过 {1}，含脚本/刚体跳过 {2}）", marked, nameSkip, scriptSkip));
        foreach (var kv in detail) sb.AppendLine("     " + kv.Key + " x" + kv.Value);
    }

    static bool HasScript(GameObject go)
    {
        for (var t = go.transform; t != null; t = t.parent)
            if (t.GetComponent<MonoBehaviour>() != null) return true;
        return false;
    }

    // ───────────────── 4) 灯光 + 7) 色调（暖白卖场 / 冷光冷柜） ─────────────────
    static void Step4_Lights(Scene scene, StringBuilder sb, out Bounds shell, out Vector3 doorDir)
    {
        var warm = new Color(1.00f, 0.92f, 0.80f);
        var sun = new Color(1.00f, 0.96f, 0.88f);
        var coolFill = new Color(0.80f, 0.88f, 1.00f);
        int pt = 0, main = 0, fill = 0;

        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.gameObject.scene != scene) continue;   // 只动便利店场景的灯
            if (l.type == LightType.Point)
            {
                l.color = warm; l.intensity = 0.7f; l.range = 4.0f; l.shadows = LightShadows.None; pt++;
                if (l.GetComponent<Renderer>() == null) l.transform.position += Vector3.down * 0.35f;
            }
            else if (l.type == LightType.Directional)
            {
                if (l.shadows != LightShadows.None) { l.color = sun; l.intensity = 0.60f; main++; }
                else { l.color = coolFill; l.intensity = 0.20f; fill++; }
            }
        }
        RenderSettings.ambientIntensity = 0.35f;
        sb.AppendLine("     环境光强度 1.0 → 0.35");
        sb.AppendLine(string.Format("【4/7】点光 {0} 盏→暖白 0.7/4m；主平行光 {1} 盏→0.60；补光 {2} 盏→冷 0.20", pt, main, fill));

        // 灯箱发光材质（暖白 / 冷柜冷光）
        var warmMat = MakeEmissive("M_LightPanel_Warm", new Color(1.00f, 0.94f, 0.82f) * 1.4f, sb);
        var coolMat = MakeEmissive("M_Fridge_Lightbox_Cool", new Color(0.72f, 0.88f, 1.00f) * 0.45f, sb);

        int lampHit = 0, fridgeHit = 0;
        var shellAcc = new Bounds();
        bool hasShell = false;
        doorDir = Vector3.zero;
        Vector3 glassC = Vector3.zero;
        bool hasGlass = false;

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string nm = r.gameObject.name;
                if (warmMat != null && (nm.Contains("LightPanel") || nm.Contains("Light_Panel")))
                {
                    r.sharedMaterial = warmMat; lampHit++;
                }
                if (coolMat != null && nm.StartsWith("SM_Fridge_Lightbox"))
                {
                    r.sharedMaterial = coolMat; fridgeHit++;
                }
                if (nm.StartsWith("SM_Fridge_Glass")) { glassC = r.bounds.center; hasGlass = true; }
                if (nm.StartsWith("SM_FridgeDoor") && hasGlass) doorDir += r.bounds.center - glassC;

                if (nm.StartsWith("SM_Wall") || nm.StartsWith("SM_Ceiling") || nm.StartsWith("SM_Counter"))
                {
                    if (!hasShell) { shellAcc = r.bounds; hasShell = true; } else shellAcc.Encapsulate(r.bounds);
                }
            }
        }
        shell = hasShell ? shellAcc : new Bounds(Vector3.zero, new Vector3(8f, 3f, 10f));
        doorDir.y = 0f;
        if (doorDir.sqrMagnitude < 0.01f) doorDir = new Vector3(0f, 0f, 1f);
        doorDir.Normalize();

        sb.AppendLine(string.Format("     灯箱材质命中 {0}，冷柜灯箱 {1}", lampHit, fridgeHit));

        // 冷柜外侧一盏冷光（把冷气感溢到过道），阴影关掉省性能
        var old = GameObject.Find("LIGHT_Fridge_Cold");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        if (hasGlass)
        {
            var go = new GameObject("LIGHT_Fridge_Cold");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = glassC + doorDir * 0.55f + Vector3.up * 0.35f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.78f, 0.90f, 1.00f);
            l.intensity = 0.45f;
            l.range = 2.0f;
            l.shadows = LightShadows.None;
            sb.AppendLine("     已加冷柜溢光 LIGHT_Fridge_Cold");
        }
    }

    static Material MakeEmissive(string name, Color emis, StringBuilder sb)
    {
        string path = MatDir + "/" + name + ".mat";
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) return null;

        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = sh;
        // 基础色直接用亮色：URP 里 _EMISSION 关键字常被 ShaderGUI 吃掉，
        // 靠"亮基色 + 附近点光"就能稳定读成发光面，自发光再叠一层做保险
        Color emissiveBase = new Color(0.94f, 0.92f, 0.86f, 1f);
        m.SetColor("_BaseColor", emissiveBase);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.55f);
        m.SetColor("_EmissionColor", emis);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        sb.AppendLine("     发光材质: " + path);
        return m;
    }

    // ───────────────────────── 5) 玻璃材质 ─────────────────────────
    static void Step5_Glass(StringBuilder sb)
    {
        FixGlass("Assets/Store/Materials/M_Env_Glass.mat", new Color(0.86f, 0.92f, 0.95f, 0.06f), 0.80f, sb);
        FixGlass("Assets/Store/Materials/M_Env_GlassFridge.mat", new Color(0.50f, 0.62f, 0.72f, 0.10f), 0.95f, sb);

        // 玻璃砖是不透明的，只提亮反射
        var block = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Block_Glass.mat");
        if (block != null)
        {
            block.SetFloat("_Smoothness", 0.55f);
            block.SetFloat("_EnvironmentReflections", 1f);
            block.SetFloat("_SpecularHighlights", 1f);
            block.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(block);
            sb.AppendLine("     M_Block_Glass 反射已提亮");
        }
        AssetDatabase.SaveAssets();
    }

    static void FixGlass(string path, Color tint, float smooth, StringBuilder sb)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { sb.AppendLine("【8】缺材质: " + path); return; }

        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Surface", 1f);                 // Transparent
        m.SetFloat("_Blend", 1f);                   // Premultiply（保留高光，雾气不糊）
        m.SetFloat("_SrcBlend", 1f);
        m.SetFloat("_DstBlend", 10f);
        m.SetFloat("_SrcBlendAlpha", 1f);
        m.SetFloat("_DstBlendAlpha", 10f);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);                    // 双面，薄玻璃从两侧都看得到
        m.SetFloat("_ReceiveShadows", 0f);
        m.SetFloat("_EnvironmentReflections", 1f);
        m.SetFloat("_SpecularHighlights", 1f);
        m.SetFloat("_BlendModePreserveSpecular", 1f);
        m.SetFloat("_AlphaClip", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.DisableKeyword("_ALPHATEST_ON");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        sb.AppendLine("【8】玻璃材质已修: " + m.name);
    }

    // ───────────────── 2) 反射探针 + 光照探针 ─────────────────
    static void Step2_Probes(Scene scene, StringBuilder sb, Bounds shell)
    {
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "REFL_Probe_Store" || root.name == "LIGHT_Probes")
                UnityEngine.Object.DestroyImmediate(root);

        // 反射探针：只渲染一次（ReflectionProbeOnce），128px，盒投影
        var pg = new GameObject("REFL_Probe_Store");
        SceneManager.MoveGameObjectToScene(pg, scene);
        pg.transform.position = new Vector3(shell.center.x, 1.45f, shell.center.z);
        var probe = pg.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;   // 实时类型 + 仅脚本触发 = 只渲一次
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        probe.size = new Vector3(shell.size.x + 0.6f, 2.9f, shell.size.z + 0.6f);
        probe.center = new Vector3(0f, 0f, 0f);
        probe.resolution = 128;
        probe.hdr = false;
        probe.boxProjection = true;
        probe.blendDistance = 0.35f;
        probe.importance = 1;
        probe.nearClipPlane = 0.05f;
        probe.farClipPlane = 40f;
        probe.cullingMask = ~0;
        var once = pg.AddComponent<ReflectionProbeOnce>();
        once.probe = probe;
        sb.AppendLine(string.Format("【2】反射探针 REFL_Probe_Store size=({0:F1},{1:F1},{2:F1})，128px，加载时渲一次",
            probe.size.x, probe.size.y, probe.size.z));

        // 光照探针网格：为将来烘焙做准备，也让动态物体（手/被抓物体）有间接光
        var lg = new GameObject("LIGHT_Probes");
        SceneManager.MoveGameObjectToScene(lg, scene);
        lg.transform.position = Vector3.zero;
        var group = lg.AddComponent<LightProbeGroup>();

        var list = new List<Vector3>();
        const int NX = 4, NZ = 6;
        float[] ys = { 0.45f, 1.45f, 2.45f };
        for (int iy = 0; iy < ys.Length; iy++)
            for (int ix = 0; ix < NX; ix++)
                for (int iz = 0; iz < NZ; iz++)
                {
                    float fx = NX == 1 ? 0.5f : ix / (float)(NX - 1);
                    float fz = NZ == 1 ? 0.5f : iz / (float)(NZ - 1);
                    float x = Mathf.Lerp(shell.min.x + 0.8f, shell.max.x - 0.8f, fx);
                    float z = Mathf.Lerp(shell.min.z + 0.8f, shell.max.z - 0.8f, fz);
                    float y = Mathf.Clamp(ys[iy], 0.3f, shell.max.y - 0.3f);
                    list.Add(new Vector3(x, y, z));
                }
        group.probePositions = list.ToArray();
        sb.AppendLine("【2】光照探针 " + list.Count + " 个（4x6x3 网格）");
    }

    // ───────────────────────── 3) URP 参数 ─────────────────────────
    static void Step3_Urp(StringBuilder sb)
    {
        var guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
        foreach (var g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (asset == null) continue;

            var so = new SerializedObject(asset);
            SetInt(so, "m_MainLightShadowmapResolution", 1024);
            SetInt(so, "m_ShadowCascadeCount", 2);
            SetFloat(so, "m_ShadowDistance", 18f);
            SetFloat(so, "m_Cascade2Split", 0.35f);
            SetBool(so, "m_SoftShadowsSupported", false);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            sb.AppendLine("【4】URP 已调: " + path + "  (阴影 18m / 2 级 / 1024 / 关软阴影 / 关附加光阴影)");
        }
        AssetDatabase.SaveAssets();
    }

    static void SetInt(SerializedObject so, string prop, int v)
    {
        var p = so.FindProperty(prop); if (p != null) p.intValue = v;
    }
    static void SetFloat(SerializedObject so, string prop, float v)
    {
        var p = so.FindProperty(prop); if (p != null) p.floatValue = v;
    }
    static void SetBool(SerializedObject so, string prop, bool v)
    {
        var p = so.FindProperty(prop); if (p != null) p.boolValue = v;
    }

    // ───────────────────────── 截图 ─────────────────────────
    static void Shots(Scene scene, Bounds shell)
    {
        Vector3 shellC = new Vector3(shell.center.x, 1.15f, shell.center.z);

        Vector3 glassC = shellC;
        Vector3 doorDir = Vector3.zero;
        bool hasGlass = false;
        Bounds counter = new Bounds(shell.center, Vector3.one);
        bool hasCounter = false;
        Vector3 doorP = shellC;
        bool hasDoor = false;

        foreach (var root in scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string nm = r.gameObject.name;
                if (nm == "SM_Fridge_Glass") { glassC = r.bounds.center; hasGlass = true; }
                else if (nm.StartsWith("SM_FridgeDoor") && hasGlass) doorDir += r.bounds.center - glassC;
                else if (nm == "SM_Counter_Top") { counter = r.bounds; hasCounter = true; }
                else if (nm.StartsWith("SM_FrontDoor")) { doorP = r.bounds.center; hasDoor = true; }
            }
        doorDir.y = 0f;
        if (doorDir.sqrMagnitude < 0.01f) doorDir = new Vector3(0f, 0f, 1f);
        doorDir.Normalize();

        // 01 卖场：从远端角落朝中心看
        Shoot("store_polish_01_卖场广角.png", new Vector3(shell.max.x - 1.0f, 1.55f, shell.max.z - 1.0f), shellC, 76f);

        // 02 入口视角：从门口往里 1.3 m
        Vector3 inward = shellC - new Vector3(doorP.x, 1.15f, doorP.z);
        inward.y = 0f;
        if (inward.sqrMagnitude < 0.01f) inward = Vector3.forward;
        inward.Normalize();
        Vector3 camDoor = new Vector3(doorP.x, 1.58f, doorP.z) + inward * 1.3f;
        Shoot("store_polish_02_入口视角.png", camDoor, shellC, 74f);

        // 03 冷柜：站在门玻璃正前方
        Vector3 camFridge = glassC + doorDir * 2.0f + Vector3.up * 0.30f;
        Shoot("store_polish_03_冷柜.png", camFridge, glassC + Vector3.up * 0.05f, 58f);

        // 04 收银台：从过道侧，斜对台面
        Vector3 toAisle = shellC - new Vector3(counter.center.x, 1.15f, counter.center.z);
        toAisle.y = 0f;
        if (toAisle.sqrMagnitude < 0.01f) toAisle = Vector3.forward;
        toAisle.Normalize();
        Vector3 camCounter = new Vector3(counter.center.x, 1.55f, counter.center.z) + toAisle * 1.5f + Vector3.up * 0.05f;
        Shoot("store_polish_04_收银台.png", camCounter, counter.center + Vector3.up * 0.10f, 62f);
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

        UnityEngine.Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }
}




