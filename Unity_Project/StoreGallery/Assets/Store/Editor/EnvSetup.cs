// CS423 便利店 —— 环境交互道具接入（店门 / 冷柜门 / 灯开关）
// 实例化 Blender 导出的 SM_EnvProps.fbx，配材质，并挂上可交互组件
// 菜单 Tools/CS423/接入环境道具
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class EnvSetup
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_envprops";
    const string FbxPath = "Assets/Store/Models/SM_EnvProps.fbx";
    const string MatDir = "Assets/Store/Materials";
    const string RootName = "Store_EnvProps_Set";

    static int attempts;
    static readonly Dictionary<string, Material> Map = new Dictionary<string, Material>();
    static Material GlassFridge;

    static EnvSetup() { EditorApplication.delayCall += TryRun; }

    [MenuItem("Tools/CS423/接入环境道具")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 环境道具接入失败: " + e); }
    }

    static void TryRun()
    {
        Debug.Log("[CS423] EnvSetup 检查：marker=" + File.Exists(Marker) + " compiling=" + EditorApplication.isCompiling + " updating=" + EditorApplication.isUpdating + " scene=" + SceneManager.GetActiveScene().path);
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Retry(); return; }
        if (SceneManager.GetActiveScene().path != ScenePath) { Retry(); return; }

        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 环境道具接入出错: " + e); }
    }

    static void Retry()
    {
        if (++attempts > 400) return;
        EditorApplication.delayCall += TryRun;
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        BuildMaterialTable();

        var old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (prefab == null) { Debug.Log("[CS423] " + FbxPath + " 还没导入完，稍后重试"); Retry(); return; }

        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        root.name = RootName;
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // 尺寸自检
        var b = new Bounds();
        bool first = true;
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        if (b.size.x > 60f) root.transform.localScale = Vector3.one * 0.01f;

        // 材质 remap
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                // 冷柜玻璃单独一份：隔着门看货会压暗两成左右，远看就能认出前面有层柜门
                Material target = (r.name.StartsWith("SM_FridgeDoor_") && mats[i].name.StartsWith("M_Env_Glass"))
                    ? GlassFridge
                    : Lookup(mats[i].name);
                if (target != null && mats[i] != target) { mats[i] = target; changed = true; }
            }
            if (changed) r.sharedMaterials = mats;
        }

        // 门框之前被结构碰撞脚本加了一个实心 BoxCollider，
        // 它把 1.8 × 2.1 的门洞整个填满，人出门之后就回不来。门框只是装饰薄框，去掉。
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name == "SM_DoorFrame")
            {
                var fc = t.GetComponent<Collider>();
                if (fc != null)
                {
                    Object.DestroyImmediate(fc);
                    Debug.Log("[CS423] 已移除门框的实心碰撞体（它是门洞回不来的原因）");
                }
            }
        }

        // 店门：双扇对开，点任意一扇两扇同步
        var doorA = AddDoor(root, "SM_FrontDoor_Swing_A", new Vector3(0f, 90f, 0f));
        var doorB = AddDoor(root, "SM_FrontDoor_Swing_B", new Vector3(0f, -90f, 0f));
        Link(doorA, doorB);

        // 冷柜柜体的实心碰撞盒按 renderer 包围盒整柜生成，把门扇所在的区域也包了进去，
        // 射线从店里打过来会先撞上这个盒子（Solid 层），随后就放弃了，表现为"柜门点不开"。
        // 把它的前表面压到门内侧（Unity z = 2.30），门扇和命中盒就都落在它前面
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name != "SM_Fridge_Body") continue;
            var bc = t.GetComponent<BoxCollider>();
            if (bc == null) continue;
            var rends = t.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) continue;
            var fbb = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) fbb.Encapsulate(rends[i].bounds);
            var oldBounds = bc.bounds;
            var mn = fbb.min; var mx = fbb.max;
            mn.z = Mathf.Max(mn.z, 2.30f);
            var c = (mn + mx) * 0.5f;
            bc.center = t.InverseTransformPoint(c);
            bc.size = t.InverseTransformVector(mx - mn);
            Debug.Log("[CS423] 冷柜柜体碰撞盒已收缩：" + oldBounds.size.ToString("F3") +
                      " -> " + bc.bounds.size.ToString("F3") + " 前表面 z=" + bc.bounds.min.z.ToString("F3"));
        }

        // 冷柜：双层推拉、2 扇，两个门各管一半。
        // 外层扇（画面左侧，管左半柜口）往 +x 滑到内层的位置 → 左半边敞开；
        // 内层扇（画面右侧，管右半柜口）往 -x 滑到外层的位置 → 右半边敞开。
        // 两扇互斥（SlideDoor 里开一扇会先关另一扇），保证任何时刻都有一侧是真敞开的
        var fridgeOuter = AddSlideDoor(root, "SM_FridgeDoor_Outer", new Vector3(1.47f, 0f, 0f));
        var fridgeInner = AddSlideDoor(root, "SM_FridgeDoor_Inner", new Vector3(-1.47f, 0f, 0f));
        LinkSlide(fridgeOuter, fridgeInner);
        DiagFridgeRight(root);

        // 灯开关（单按钮）：店内顶灯 4 盏 + 4 块灯板 + 环境光
        var interiorLights = new List<Light>();
        var panels = new List<Renderer>();
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.name.Contains("Light_Panel")) interiorLights.Add(l);
        }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.name.StartsWith("SM_LightPanel")) panels.Add(r);
        }
        SetupSwitch(root, "SM_SwitchPanel_Btn01", interiorLights.ToArray(), panels.ToArray(), null, true);
        Debug.Log("[CS423] 灯开关：顶灯 " + interiorLights.Count + " 盏 / 灯板 " + panels.Count + " 块");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 环境道具接入完成：平开门 2 扇 / 推拉门 2 扇 / 开关 1 个");
    }

    static Transform FindDeep(GameObject root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    // 门扇公共准备：碰撞体 + 隐形命中盒 + 交互体登记。返回门扇 Transform，box 通过 out 给出
    static Transform PrepareDoor(GameObject root, string objName, out BoxCollider box)
    {
        box = null;
        var t = FindDeep(root, objName);
        if (t == null) { Debug.LogWarning("[CS423] 找不到门 " + objName); return null; }

        var go = t.gameObject;
        go.layer = 0;

        box = go.GetComponent<BoxCollider>();
        if (box == null) box = go.AddComponent<BoxCollider>();
        FillBounds(t, box, false);

        // 门扇本身只有几厘米厚，两扇之间还留着缝，射线很容易从缝里穿过去，
        // 表现为"点门没反应"。这里再叠一个看不见、稍厚稍大的命中盒（随门扇一起动），
        // 并把两个 collider 都显式登记到交互体上，保证射线一定落得住
        var oldHit = t.Find(objName + "_Hit");
        if (oldHit != null) Object.DestroyImmediate(oldHit.gameObject);

        var hit = new GameObject(objName + "_Hit");
        hit.transform.SetParent(t, false);
        hit.layer = 0;
        var hb = hit.AddComponent<BoxCollider>();
        // 朝玩家方向（-z）前移并加厚：柜体的 Solid 碰撞盒前表面大约在 z 2.19，
        // 内层门扇（z 2.204 起）比它更靠后，射线会先撞上柜体的实心盒子然后放弃 ——
        // 这就是"点右边门没反应、点左边门有反应"的原因。命中盒必须伸到柜体盒子前面
        hb.center = box.center + new Vector3(0f, 0f, -0.03f);
        hb.size = new Vector3(
            box.size.x + 0.02f,          // 只比门扇宽 1 cm 边：两扇的命中盒只重叠约 2 cm，
            box.size.y * 1.02f,          // 点哪扇就命中哪扇，不会大量抢到隔壁那扇
            Mathf.Max(box.size.z + 0.10f, 0.19f));

        var xi = go.GetComponent<XRSimpleInteractable>();
        if (xi == null) xi = go.AddComponent<XRSimpleInteractable>();
        xi.colliders.Clear();
        xi.colliders.Add(box);
        xi.colliders.Add(hb);
        return t;
    }

    static TogglePivot AddDoor(GameObject root, string objName, Vector3 openEuler)
    {
        BoxCollider box;
        var t = PrepareDoor(root, objName, out box);
        if (t == null) return null;

        var tp = t.GetComponent<TogglePivot>();
        if (tp == null) tp = t.gameObject.AddComponent<TogglePivot>();
        tp.pivot = t;
        tp.openEuler = openEuler;
        tp.speed = 7f;

        Debug.Log("[CS423] 平开门：" + objName + " 打开角度 " + openEuler);
        return tp;
    }

    static SlideDoor AddSlideDoor(GameObject root, string objName, Vector3 openLocalOffset)
    {
        BoxCollider box;
        var t = PrepareDoor(root, objName, out box);
        if (t == null) return null;

        var sd = t.GetComponent<SlideDoor>();
        if (sd == null) sd = t.gameObject.AddComponent<SlideDoor>();
        sd.openLocalOffset = openLocalOffset;
        sd.speed = 5f;

        Debug.Log("[CS423] 推拉门：" + objName + " 位移 " + openLocalOffset);
        return sd;
    }

    static void LinkSlide(SlideDoor a, SlideDoor b)
    {
        if (a == null || b == null) return;
        a.linked = new SlideDoor[] { b };
        b.linked = new SlideDoor[] { a };
    }

    static void Link(TogglePivot a, TogglePivot b)
    {
        if (a == null || b == null) return;
        a.linked = new TogglePivot[] { b };
        b.linked = new TogglePivot[] { a };
    }

    // 诊断：从店内几处朝冷柜右半边门发物理射线，列出命中；并打印两扇门的交互登记情况
    // 注：Physics.RaycastAll 的返回顺序不按距离排，一律看 d= 后面的距离值
    static void DiagFridgeRight(GameObject root)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name != "SM_Fridge_Body") continue;
            var bc2 = t.GetComponent<BoxCollider>();
            Debug.Log("[CS423] diag 柜体碰撞盒 " + (bc2 != null ? bc2.bounds.ToString("F3") : "无"));
        }

        foreach (var n in new string[] { "SM_FridgeDoor_Outer", "SM_FridgeDoor_Inner" })
        {
            var t = FindDeep(root, n);
            if (t == null) { Debug.LogWarning("[CS423] diag 找不到 " + n); continue; }
            var bc = t.GetComponent<BoxCollider>();
            var xi = t.GetComponent<XRSimpleInteractable>();
            var hit = t.Find(n + "_Hit");
            var hbc = hit != null ? hit.GetComponent<BoxCollider>() : null;
            Debug.Log(string.Format(
                "[CS423] diag {0} pos {1} / box {2} c {3} / hit {4} c {5} / xr={6} colliders={7} layers={8}",
                n, t.position.ToString("F3"),
                bc != null ? bc.bounds.size.ToString("F3") : "无",
                bc != null ? bc.bounds.center.ToString("F3") : "无",
                hbc != null ? hbc.bounds.size.ToString("F3") : "缺命中盒",
                hbc != null ? hbc.bounds.center.ToString("F3") : "无",
                xi != null, xi != null ? xi.colliders.Count.ToString() : "-",
                xi != null ? xi.interactionLayers.value.ToString() : "-"));
        }

        var from = new Vector3[] {
            new Vector3(1.60f, 1.30f, 0.60f),
            new Vector3(1.70f, 0.90f, 0.90f),
            new Vector3(1.20f, 1.55f, 1.10f),
            new Vector3(1.95f, 1.10f, 1.40f),
        };
        var to = new Vector3[] {
            new Vector3(1.60f, 1.30f, 2.28f),
            new Vector3(1.70f, 0.90f, 2.28f),
            new Vector3(1.20f, 1.55f, 2.28f),
            new Vector3(1.95f, 1.10f, 2.28f),
        };
        for (int i = 0; i < from.Length; i++)
        {
            var dir = to[i] - from[i];
            var hits = Physics.RaycastAll(from[i], dir.normalized, dir.magnitude + 0.6f);
            var sb = new System.Text.StringBuilder();
            int shown = 0;
            foreach (var h in hits)
            {
                if (shown++ >= 4) break;
                sb.Append(" " + h.collider.name + "[L" + h.collider.gameObject.layer + "]" +
                          "d=" + h.distance.ToString("F2") +
                          (h.collider.isTrigger ? "(T)" : ""));
            }
            Debug.Log("[CS423] diag 射线 " + i + " 命中 " + hits.Length + " ->" + sb);
        }
    }

    static void SetupSwitch(GameObject root, string objName, Light[] lights, Renderer[] emissive, Renderer[] signs, bool affectAmbient)
    {
        var t = FindDeep(root, objName);
        if (t == null) { Debug.LogWarning("[CS423] 找不到开关 " + objName); return; }

        var go = t.gameObject;
        go.layer = 0;

        var box = go.GetComponent<BoxCollider>();
        if (box == null) box = go.AddComponent<BoxCollider>();
        // 面板已经放大到 13 × 16.5 cm，命中区再比它大一圈，瞄个大概就能按到
        box.center = new Vector3(0f, 0f, -0.014f);
        box.size = new Vector3(0.190f, 0.240f, 0.100f);

        if (go.GetComponent<XRSimpleInteractable>() == null) go.AddComponent<XRSimpleInteractable>();
        var ls = go.GetComponent<LightSwitch>();
        if (ls == null) ls = go.AddComponent<LightSwitch>();
        ls.lights = lights;
        ls.emissive = emissive;
        ls.signs = signs;
        ls.startOn = true;
        ls.affectAmbient = affectAmbient;
    }

    static void FillBounds(Transform t, BoxCollider box, bool expand)
    {
        var rends = t.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return;
        var b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        box.center = t.InverseTransformPoint(b.center);
        box.size = t.InverseTransformVector(b.size);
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

        Mat("M_Env_Alu", 0.70f, 0.72f, 0.74f, 0.75f, 0.50f);
        Mat("M_Env_Handle", 0.15f, 0.16f, 0.18f, 0.60f, 0.55f);
        Mat("M_Env_Switch", 0.93f, 0.93f, 0.90f, 0.00f, 0.55f);
        Mat("M_Env_SwitchBtn", 0.86f, 0.86f, 0.83f, 0.00f, 0.65f);

        // 玻璃都用 URP Lit 透明通道。关键两条：Smoothness 必须低（大于 0.5 时灯管会在玻璃上打出
        // 大片白斑，把后面盖住），不透明度靠 _BaseColor 的 alpha 控制。

        // 店门玻璃：接近无色，站在店里要能透过门看清门外街道
        SetupGlass(Mat("M_Env_Glass", 0.88f, 0.92f, 0.94f, 0.00f, 0.16f),
                   new Color(0.88f, 0.92f, 0.94f, 0.10f), 0.16f, false);

        // 冷柜玻璃：偏暗偏冷的灰蓝，28% 不透明度 —— 关门时柜里商品被压暗约两成，
        // 一眼能看出"隔着一层柜门"，但标签文字仍然清楚。开一点点环境反射，玻璃面上才有淡微光泽
        GlassFridge = Mat("M_Env_GlassFridge", 0.34f, 0.40f, 0.44f, 0.00f, 0.20f);
        if (GlassFridge != null)
        {
            Map.Remove("M_Env_GlassFridge");   // 不走名字匹配，只由冷柜门扇显式引用
            SetupGlass(GlassFridge, new Color(0.34f, 0.40f, 0.44f, 0.28f), 0.20f, true);
        }

        AssetDatabase.SaveAssets();
    }

    // 把一块 URP Lit 材质切成透明玻璃
    static void SetupGlass(Material m, Color tint, float smoothness, bool envRefl)
    {
        if (m == null) return;
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_AlphaClip", 0f);
        m.SetFloat("_SpecularHighlights", 0f);
        m.SetFloat("_EnvironmentReflections", envRefl ? 1f : 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.SetColor("_BaseColor", tint);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
    }

    static Material Mat(string name, float r, float g, float b, float metallic, float smoothness)
    {
        string path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) { Debug.LogError("[CS423] 找不到 URP Lit"); return null; }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", new Color(r, g, b, 1f));
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        Map[name] = mat;
        return mat;
    }
}
