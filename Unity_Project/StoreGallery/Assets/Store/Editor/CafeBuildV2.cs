// 一次性：咖啡店 URP 材质 + 空气墙拆开口 + 灯光 + 截图
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeBuildV2
{
    const string Marker = "Assets/Store/.cafe_build_v2";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string ReportD = @"D:\CS423期末项目资源\06_Preview";
    const string Report = ReportD + @"\cafe_build_v2.txt";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV2() { EditorApplication.delayCall += TryRun; }

    class P { public Color c; public float sm, met; public Color em; public float emMul; public bool tr; public float a; public P(Color c, float sm, float met) { this.c = c; this.sm = sm; this.met = met; em = Color.black; emMul = 0; tr = false; a = 1; } }

    static P Trans(Color c, float a, float sm) { var p = new P(c, sm, 0f); p.tr = true; p.a = a; return p; }
    static P Emissive(Color c, Color e, float mul) { var p = new P(c, .5f, 0f); p.em = e; p.emMul = mul; return p; }

    static P Spec(string n)
    {
        Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        switch (n)
        {
            case "M_Cafe_Wall": return new P(C(.84f, .82f, .77f), .15f, 0f);
            case "M_Cafe_Floor": return new P(C(.19f, .135f, .095f), .38f, 0f);
            case "M_Cafe_Ceiling": return new P(C(.90f, .90f, .88f), .10f, 0f);
            case "M_Cafe_Wood": return new P(C(.19f, .128f, .082f), .45f, 0f);
            case "M_Cafe_Cabinet": return new P(C(.135f, .155f, .145f), .40f, 0f);
            case "M_Cafe_DarkTop": return new P(C(.185f, .18f, .17f), .55f, 0f);
            case "M_Cafe_Stone": return new P(C(.40f, .39f, .37f), .50f, 0f);
            case "M_Cafe_Metal": return new P(C(.145f, .155f, .16f), .65f, .80f);
            case "M_Cafe_Frame": return new P(C(.06f, .062f, .066f), .50f, .50f);
            case "M_Cafe_Glass": return Trans(C(.72f, .78f, .80f), .22f, .95f);
            case "M_Cafe_WinGlass": return Trans(C(.70f, .78f, .82f), .28f, .95f);
            case "M_Cafe_CaseGlass": return Trans(C(.80f, .86f, .86f), .16f, .95f);
            case "M_Cafe_Hopper": return Trans(C(.80f, .78f, .74f), .62f, .60f);
            case "M_Cafe_Lamp": return Emissive(C(.90f, .88f, .84f), new Color(1f, .95f, .88f), 4f);
            case "M_Cafe_Sign": return Emissive(C(.92f, .94f, .96f), new Color(1f, 1f, 1f), 5f);
            case "M_Cafe_ScreenUI": return Emissive(C(.62f, .80f, .78f), new Color(.62f, .80f, .78f), 1.3f);
            case "M_Cafe_Logo": return new P(C(.028f, .20f, .17f), .30f, 0f);
            case "M_Cafe_Menu": return new P(C(.048f, .082f, .072f), .40f, 0f);
            case "M_Cafe_MenuLine": return new P(C(.86f, .87f, .84f), .35f, 0f);
            case "M_Cafe_Cloth": return new P(C(.072f, .13f, .10f), .10f, 0f);
            case "M_Cafe_Seam": return new P(C(.15f, .11f, .082f), .40f, 0f);
            case "M_Cafe_ShelfWood": return new P(C(.215f, .152f, .10f), .40f, 0f);
            case "M_Cafe_ArtFrame": return new P(C(.135f, .092f, .062f), .40f, 0f);
            case "M_Cafe_ArtA": return new P(C(.10f, .18f, .14f), .40f, 0f);
            case "M_Cafe_ArtB": return new P(C(.35f, .22f, .12f), .40f, 0f);
            case "M_Cafe_ScreenBody": return new P(C(.10f, .11f, .11f), .50f, .10f);
            case "M_Cafe_Btn": return new P(C(.45f, .45f, .45f), .55f, .30f);
            case "M_Cafe_Leaf": return new P(C(.10f, .26f, .12f), .30f, 0f);
            case "M_Cafe_Pot": return new P(C(.35f, .20f, .15f), .30f, 0f);
            case "M_Block_Wall": return new P(C(.56f, .54f, .51f), .20f, 0f);
        }
        return new P(new Color(.6f, .6f, .6f), .3f, 0f);
    }

    static Material GetOrMake(string name)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Store/Materials", "Cafe");
        var path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (name == "M_Block_Wall")
        {
            var exist = AssetDatabase.FindAssets("M_Block_Wall t:Material")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.StartsWith(MatDir))
                .Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault();
            if (exist != null) return exist;
        }
        bool isNew = m == null;
        if (isNew)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        var sp = Spec(name);
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        var c = sp.c; c.a = sp.a;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", sp.sm);
        m.SetFloat("_Metallic", sp.met);
        if (sp.emMul > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", sp.em * sp.emMul);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }
        if (sp.tr)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }
        else
        {
            m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = -1;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("[CAFE-V2] 非 Store 场景"); return; }

        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");
        if (root == null) { sb.AppendLine("[错误] 未找到 CAFE_Root"); File.WriteAllText(Report, sb.ToString()); File.WriteAllText(Marker, "v2"); return; }

        // 1) 材质
        var cache = new System.Collections.Generic.Dictionary<string, Material>();
        int swapped = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var src = r.sharedMaterial != null ? r.sharedMaterial.name.Replace(" (Instance)", "") : null;
            if (string.IsNullOrEmpty(src)) continue;
            if (!cache.TryGetValue(src, out var m)) { m = GetOrMake(src); cache[src] = m; }
            if (m == null) continue;
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != m) { mats[i] = m; changed = true; }
            }
            if (changed) { r.sharedMaterials = mats; swapped++; }
        }
        sb.AppendLine($"材质替换: {swapped} 个渲染器, {cache.Count} 种材质");
        AssetDatabase.SaveAssets();

        // 2) 补缝墙材质
        var seam = GameObject.Find("Store_Street_Set/SM_Block_SeamWall_Cafe");
        if (seam != null)
        {
            var mr = seam.GetComponent<Renderer>();
            if (mr != null) mr.sharedMaterial = GetOrMake("M_Block_Wall");
        }

        // 3) 空气墙开口：Street_AirWall_ShopL 覆盖 -18.9..0，需挖开 -7.85..-6.45
        var aw = GameObject.Find("Street_AirWall_ShopL");
        if (aw != null)
        {
            var bc = aw.GetComponent<BoxCollider>();
            if (bc != null)
            {
                // 保留左段 -18.90..-7.85
                float lenA = 11.05f;
                bc.size = new Vector3(lenA, 3f, 0.2f);
                bc.center = new Vector3(-3.925f, 1.5f, 0f);
                sb.AppendLine($"AirWall_ShopL 改为 -18.90..-7.85 (len {lenA})");
            }
            var b = GameObject.Find("Street_AirWall_ShopL_B");
            if (b == null)
            {
                b = new GameObject("Street_AirWall_ShopL_B");
                b.transform.SetParent(aw.transform.parent, false);
                b.transform.position = new Vector3(-3.225f, 0f, -3.12f);
                var nbc = b.AddComponent<BoxCollider>();
                nbc.size = new Vector3(6.45f, 3f, 0.2f);
                nbc.center = new Vector3(0f, 1.5f, 0f);
            }
            sb.AppendLine("AirWall_ShopL_B 覆盖 -6.45..0.00");
        }
        else sb.AppendLine("[警告] 未找到 Street_AirWall_ShopL");

        // 4) 店内传送区（复制现有 TeleportArea 上的组件，避免直接引用 XRI 类型）
        var ta = GameObject.Find("Cafe_TeleportArea");
        if (ta == null)
        {
            ta = new GameObject("Cafe_TeleportArea");
            ta.transform.position = new Vector3(-7.10f, 0f, 0.70f);
            var tb = ta.AddComponent<BoxCollider>();
            tb.size = new Vector3(3.60f, 0.1f, 7.40f);
            tb.center = new Vector3(0f, -0.05f, 0f);
            var srcArea = GameObject.Find("TeleportArea");
            if (srcArea != null)
            {
                foreach (var c in srcArea.GetComponents<Component>())
                {
                    if (c == null || c is Transform || c is Collider || c is MeshRenderer || c is MeshFilter) continue;
                    UnityEditorInternal.ComponentUtility.CopyComponent(c);
                    UnityEditorInternal.ComponentUtility.PasteComponentAsNew(ta);
                }
                sb.AppendLine("新建 Cafe_TeleportArea（组件从 TeleportArea 复制）");
            }
            else sb.AppendLine("新建 Cafe_TeleportArea（未找到样板 TeleportArea）");
        }

        // 5) 灯光
        var lp = GameObject.Find("CAFE_Lights");
        if (lp != null) Object.DestroyImmediate(lp);
        lp = new GameObject("CAFE_Lights");
        var defs = new (string name, Vector3 pos, float inten, float range)[] {
            ("LGT_Cafe_01",        new Vector3(-6.10f, 2.35f,  3.05f),  6.0f, 5.0f),
            ("LGT_Cafe_02",        new Vector3(-7.10f, 2.35f,  3.05f),  6.0f, 5.0f),
            ("LGT_Cafe_03",        new Vector3(-7.05f, 2.35f, -1.45f),  6.5f, 5.0f),
            ("LGT_Cafe_Entry",     new Vector3(-7.10f, 2.60f, -2.60f),  4.5f, 4.5f),
            ("LGT_Cafe_OrderSpot", new Vector3(-5.75f, 2.85f,  2.52f),  2.0f, 3.0f),
            ("LGT_Cafe_Sconce",    new Vector3(-5.42f, 1.95f, -2.56f),  2.5f, 3.5f),
        };
        foreach (var d in defs)
        {
            var go = new GameObject(d.name);
            go.transform.SetParent(lp.transform, false);
            go.transform.position = d.pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, .87f, .72f);
            l.intensity = d.inten;
            l.range = d.range;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.55f;
        }
        sb.AppendLine($"灯光: {defs.Length} 盏点光");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        // 6) 截图
        Directory.CreateDirectory(ReportD);
        var shots = new (string name, Vector3 pos, Vector3 look)[] {
            ("cafe_unity_01_门面",   new Vector3(-6.90f, 1.65f, -7.20f), new Vector3(-6.90f, 1.55f, -3.15f)),
            ("cafe_unity_02_街景关系", new Vector3(-1.60f, 3.20f, -9.20f), new Vector3(-6.20f, 1.40f, -2.60f)),
            ("cafe_unity_03_门口向内", new Vector3(-7.15f, 1.60f, -3.40f), new Vector3(-7.15f, 1.35f,  2.20f)),
            ("cafe_unity_04_吧台",   new Vector3(-7.20f, 1.60f,  0.10f), new Vector3(-6.90f, 1.10f,  3.60f)),
        };
        var camGo = new GameObject("TMP_CafeCam");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 46f;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 120f;
        var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        foreach (var s in shots)
        {
            camGo.transform.position = s.pos;
            camGo.transform.LookAt(s.look, Vector3.up);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            var bytes = tex.EncodeToPNG();
            var outPath = Path.Combine(ReportD, s.name + ".png");
            File.WriteAllBytes(outPath, bytes);
            sb.AppendLine("shot -> " + outPath);
        }
        Object.DestroyImmediate(camGo);

        File.WriteAllText(Report, sb.ToString());
        File.WriteAllText(Marker, "v2");
        Debug.Log("[CAFE-V2] 完成 " + Report);
    }
}
