// 一次性：搭咖啡店交互链（点单屏 / 热区 / 咖啡杯 / 座位 / 感应门）+ 出验收图
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine; // build-seq:1
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class CafeChainBuild
{
    const string Marker = "Assets/Store/.cafe_chain_v9";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";
    const string FontPath = "Assets/Gallery/Fonts/SimHei.ttf";

    static StringBuilder log = new StringBuilder();
    static Font font;

    static CafeChainBuild() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v9"); }
        catch (System.Exception e)
        {
            File.WriteAllText(Path.Combine(Dir, "cafe_chain_error.txt"), e.ToString());
            File.WriteAllText(Path.Combine(Dir, "cafe_chain_log.txt"), log.ToString() + "\n" + e);
            Debug.LogError("[CAFE-CHAIN] " + e);
        }
    }

    static void Run()
    {
        log.Clear();
        var root = GameObject.Find("CAFE_Root");
        if (root == null) { log.AppendLine("CAFE_Root 缺失"); return; }
        font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (font == null) { log.AppendLine("字体缺失 " + FontPath); return; }

        // 清理上一版生成物（含被隐藏的杯子，GameObject.Find 查不到非激活物，所以按层级遍历）
        foreach (var n in new[] { "CAFE_Interact", "CAFE_Hotspots", "CAFE_Seats", "CAFE_Cup", "CAFE_CupCoaster", "CAFE_Door" })
        {
            var hits = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == n).Select(t => t.gameObject).ToArray();
            foreach (var go in hits) Object.DestroyImmediate(go);
            if (hits.Length > 0) log.AppendLine("清掉旧物 " + n + " ×" + hits.Length);
        }

        Material cupWhite = Mat("M_Cafe_CupWhite", new Color(.93f, .92f, .89f), .30f);
        Material coffeeMat = Mat("M_Cafe_Coffee", new Color(.17f, .095f, .055f), .45f);
        Material logoMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Cafe_Logo.mat");
        if (logoMat == null) logoMat = Mat("M_Cafe_Logo", new Color(.055f, .33f, .28f), .25f);

        // ---------- 点单屏（世界空间 Canvas，与便利店背包面板同一套做法） ----------
        var screenRoot = new GameObject("CAFE_Interact");
        screenRoot.transform.SetParent(root.transform, false);
        screenRoot.transform.position = new Vector3(-5.740f, 1.4355f, 2.4875f);
        screenRoot.transform.rotation = Quaternion.identity;
        screenRoot.transform.localScale = Vector3.one * 0.00045f;

        var canvas = screenRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var srt = (RectTransform)screenRoot.transform;
        srt.sizeDelta = new Vector2(700f, 420f);

        var bgGo = new GameObject("BG");
        bgGo.transform.SetParent(screenRoot.transform, false);
        var bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(.055f, .105f, .125f, 1f);
        bgImg.raycastTarget = false;

        Text header = UiText(screenRoot.transform, "T_Header", 0.86f, 0.985f, 32, new Color(.66f, .92f, .86f));
        Text[] rows = new Text[3];
        rows[0] = UiText(screenRoot.transform, "T_Row0", 0.60f, 0.80f, 34, new Color(.90f, .93f, .95f));
        rows[1] = UiText(screenRoot.transform, "T_Row1", 0.40f, 0.60f, 34, new Color(.90f, .93f, .95f));
        rows[2] = UiText(screenRoot.transform, "T_Row2", 0.20f, 0.40f, 34, new Color(.90f, .93f, .95f));
        Text footer = UiText(screenRoot.transform, "T_Footer", 0.02f, 0.18f, 28, new Color(.60f, .95f, .72f));

        // ---------- 热区 ----------
        var hot = new GameObject("CAFE_Hotspots");
        hot.transform.SetParent(root.transform, false);

        var rowsY = new[] { 1.4733f, 1.4355f, 1.3977f };
        for (int i = 0; i < 3; i++)
            Box(hot.transform, "CAFE_Hot_Menu_" + i, new Vector3(-5.740f, rowsY[i], 2.470f),
                new Vector3(0.29f, 0.032f, 0.012f), CafeHotspotKind.MenuItem, i);

        Box(hot.transform, "CAFE_Hot_Confirm", new Vector3(-5.740f, 1.3599f, 2.470f),
            new Vector3(0.29f, 0.028f, 0.012f), CafeHotspotKind.Confirm, 0);

        Box(hot.transform, "CAFE_Hot_Pay", new Vector3(-7.050f, 1.150f, 2.545f),
            new Vector3(0.36f, 0.20f, 0.28f), CafeHotspotKind.Pay, 0);

        // 取杯改成自动出杯（结账满 2 秒杯子自己出现在托盘上），不再需要点击热区

        // 座位：坐垫 + 靠背各一个热区，站着也好点
        var seats = new[]
        {
            new Vector3(-6.05f, 0f, -0.73f), new Vector3(-6.05f, 0f, -2.17f),
            new Vector3(-8.05f, 0f, -0.73f), new Vector3(-8.05f, 0f, -2.17f)
        };
        var backZ = new[] { -0.55f, -2.36f, -0.55f, -2.36f };
        for (int i = 0; i < 4; i++)
        {
            Box(hot.transform, "CAFE_Hot_Seat_" + i,
                new Vector3(seats[i].x, 0.47f, seats[i].z), new Vector3(0.42f, 0.12f, 0.42f),
                CafeHotspotKind.Seat, i);
            Box(hot.transform, "CAFE_Hot_SeatBack_" + i,
                new Vector3(seats[i].x, 0.66f, backZ[i]), new Vector3(0.44f, 0.44f, 0.10f),
                CafeHotspotKind.Seat, i);
        }

        // ---------- 座位视点 ----------
        var seatRoot = new GameObject("CAFE_Seats");
        seatRoot.transform.SetParent(root.transform, false);
        var eyePos = new[]
        {
            new Vector3(-6.05f, 1.15f, -0.85f), new Vector3(-6.05f, 1.15f, -2.05f),
            new Vector3(-8.05f, 1.15f, -0.85f), new Vector3(-8.05f, 1.15f, -2.05f)
        };
        var eyeDir = new[] { new Vector3(0, 0, -1), new Vector3(0, 0, 1), new Vector3(0, 0, -1), new Vector3(0, 0, 1) };
        var eyes = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject("CAFE_SeatEye_" + i);
            go.transform.SetParent(seatRoot.transform, false);
            go.transform.position = eyePos[i];
            // 坐下时略微低头看向桌面（+18° 在 Unity 里是俯视），不然整幅画面全是门口
            var flatLook = Quaternion.LookRotation(eyeDir[i], Vector3.up);
            go.transform.rotation = flatLook * Quaternion.Euler(18f, 0f, 0f);
            eyes[i] = go.transform;
        }

        // ---------- 咖啡杯 ----------
        var cup = new GameObject("CAFE_Cup");
        cup.transform.SetParent(root.transform, false);
        cup.transform.position = new Vector3(-5.460f, 1.067f, 2.540f);

        // 取杯位的小托盘（杯子取走后留个标记，说明这里能取杯）
        var metalMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Cafe_Metal.mat");
        Prim(root.transform, "CAFE_CupCoaster", PrimitiveType.Cylinder,
            new Vector3(-5.460f, 1.0635f, 2.540f), new Vector3(0.190f, 0.0035f, 0.190f), metalMat);

        // 微发光杯身材质：杯子自动出现在柜台上时，靠这点微弱反光让玩家注意到
        var cupGlow = GlowMat("M_Cafe_CupGlow", new Color(.93f, .92f, .89f), new Color(.16f, .145f, .11f));

        var body = Prim(cup.transform, "CupBody", PrimitiveType.Cylinder, new Vector3(0f, 0.050f, 0f), new Vector3(0.068f, 0.050f, 0.068f), cupGlow);
        var sleeve = Prim(cup.transform, "CupSleeve", PrimitiveType.Cylinder, new Vector3(0f, 0.048f, 0f), new Vector3(0.073f, 0.026f, 0.073f), logoMat);
        var surface = Prim(cup.transform, "CupCoffee", PrimitiveType.Cylinder, new Vector3(0f, 0.097f, 0f), new Vector3(0.058f, 0.003f, 0.058f), coffeeMat);

        // 碰撞盒放大一点，射线更好瞄
        var bc = cup.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.05f, 0f);
        bc.size = new Vector3(0.11f, 0.12f, 0.11f);
        var rb = cup.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        var grab = cup.AddComponent<XRGrabInteractable>();
        grab.throwOnDetach = false;
        var cc = cup.AddComponent<CafeCup>();
        cc.coffeeSurface = surface.transform;
        cup.SetActive(false);

        // ---------- 感应玻璃门 ----------
        Transform leafL = FindUnder(root, "SM_Cafe_DoorGlass_L");
        Transform leafR = FindUnder(root, "SM_Cafe_DoorGlass_R");

        // 门玻璃换成更"看得见"的一版：直接继承现有透明玻璃材质的设置，只调颜色/透明度
        var doorMat = CloneGlass("M_Cafe_DoorGlass", new Color(.74f, .80f, .82f, .34f));
        if (leafL != null && doorMat != null) leafL.GetComponent<MeshRenderer>().sharedMaterial = doorMat;
        if (leafR != null && doorMat != null) leafR.GetComponent<MeshRenderer>().sharedMaterial = doorMat;

        var doorGo = new GameObject("CAFE_Door");
        doorGo.transform.SetParent(root.transform, false);
        var door = doorGo.AddComponent<CafeDoor>();
        door.doorCenter = new Vector3(-7.15f, 0f, -3.18f);

        if (leafL != null && leafR != null)
        {
            Vector3 hingeL = new Vector3(-6.440f, 0f, -3.180f);
            Vector3 hingeR = new Vector3(-7.860f, 0f, -3.180f);
            Vector3 outDir = new Vector3(0f, 0f, -1f);

            var l = Pose(leafL, hingeL, new Vector3(-1f, 0f, 0f), outDir);
            var r = Pose(leafR, hingeR, new Vector3(1f, 0f, 0f), outDir);
            log.AppendLine($"门 L closed={l.closedAngle:0.0} open={l.openAngle:0.0}  R closed={r.closedAngle:0.0} open={r.openAngle:0.0}");

            door.closedL = l.closedRot; door.openL = l.openRot;
            door.closedR = r.closedRot; door.openR = r.openRot;
            door.posLClosed = l.closedPos; door.posLOpen = l.openPos;
            door.posRClosed = r.closedPos; door.posROpen = r.openPos;
            door.leafL = leafL; door.leafR = leafR;

            // 场景里先摆成关闭状态
            leafL.position = l.closedPos; leafL.rotation = l.closedRot;
            leafR.position = r.closedPos; leafR.rotation = r.closedRot;
        }
        else log.AppendLine("找不到门玻璃：L=" + (leafL != null) + " R=" + (leafR != null));

        // ---------- 状态机 ----------
        var sys = root.GetComponent<CafeOrderSystem>();
        if (sys == null) sys = root.AddComponent<CafeOrderSystem>();
        sys.header = header;
        sys.rows = rows;
        sys.footer = footer;
        sys.cup = cup;
        sys.cupHome = cup.transform;
        sys.seatEyes = eyes;
        sys.Refresh();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        // ---------- 出图 ----------
        Shot("cafe_chain_01_点单屏", new Vector3(-5.740f, 1.470f, 1.620f), new Vector3(-5.740f, 1.436f, 2.486f), 40f);

        // 临时摆一个「已下单」画面
        sys.header.text = "点单  余额 ¥100";
        sys.rows[0].text = "  美式   ¥18"; sys.rows[0].color = new Color(.86f, .90f, .92f);
        sys.rows[1].text = "> 拿铁   ¥22"; sys.rows[1].color = new Color(1f, .86f, .42f);
        sys.rows[2].text = "  卡布奇诺  ¥24"; sys.rows[2].color = new Color(.86f, .90f, .92f);
        sys.footer.text = "已下单 ¥22 · 到收银台";
        Shot("cafe_chain_02_已下单", new Vector3(-5.860f, 1.500f, 1.520f), new Vector3(-5.740f, 1.436f, 2.486f), 42f);
        sys.Refresh();

        cup.SetActive(true);
        Shot("cafe_chain_03_取杯位", new Vector3(-5.460f, 1.330f, 1.880f), new Vector3(-5.460f, 1.120f, 2.540f), 40f);
        cup.SetActive(false);

        Shot("cafe_chain_04_坐姿视角", eyes[0].position, eyes[0].position + eyes[0].forward * 2f, 55f);
        Shot("cafe_chain_05_门口闭合", new Vector3(-7.150f, 1.600f, -5.900f), new Vector3(-7.150f, 1.200f, -3.200f), 48f);

        File.WriteAllText(Path.Combine(Dir, "cafe_chain_log.txt"), log.ToString());
        Debug.Log("[CAFE-CHAIN] 完成");
    }

    struct PoseOut
    {
        public float closedAngle, openAngle;
        public Vector3 closedPos, openPos;
        public Quaternion closedRot, openRot;
    }

    static PoseOut Pose(Transform leaf, Vector3 hinge, Vector3 wallDir, Vector3 outDir)
    {
        var b = leaf.GetComponent<Renderer>().bounds;
        Vector3 u = b.center - hinge; u.y = 0f; u.Normalize();

        float ca = Vector3.SignedAngle(u, wallDir, Vector3.up);
        float oa = Vector3.SignedAngle(u, outDir, Vector3.up);

        Vector3 bp = leaf.position;
        Quaternion bq = leaf.rotation;

        var o = new PoseOut();
        o.closedAngle = ca; o.openAngle = oa;
        o.closedPos = hinge + Quaternion.AngleAxis(ca, Vector3.up) * (bp - hinge);
        o.closedRot = Quaternion.AngleAxis(ca, Vector3.up) * bq;
        o.openPos = hinge + Quaternion.AngleAxis(oa, Vector3.up) * (bp - hinge);
        o.openRot = Quaternion.AngleAxis(oa, Vector3.up) * bq;
        return o;
    }

    static Material CloneGlass(string name, Color c)
    {
        string p = MatDir + "/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (existing != null) { existing.SetColor("_BaseColor", c); EditorUtility.SetDirty(existing); return existing; }

        var src = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Cafe_Glass.mat");
        if (src == null) return null;
        var m = new Material(src);
        m.SetColor("_BaseColor", c);
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    // 带微弱自发光的材质（URP Lit）：杯子自动出现在柜台上时靠这点光被注意到
    static Material GlowMat(string name, Color baseColor, Color emission)
    {
        string p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Cafe_CupWhite.mat");
            m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, p);
        }
        m.SetColor("_BaseColor", baseColor);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform FindUnder(GameObject root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static Material Mat(string name, Color c, float smooth)
    {
        string p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, p);
        }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Text UiText(Transform parent, string name, float aMinY, float aMaxY, int size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.03f, aMinY);
        rt.anchorMax = new Vector2(0.97f, aMaxY);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var t = go.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.color = color;
        t.text = "";
        return t;
    }

    static GameObject Prim(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        var mr = go.GetComponent<MeshRenderer>();
        if (mat != null) mr.sharedMaterial = mat;
        return go;
    }

    static GameObject Box(Transform parent, string name, Vector3 worldPos, Vector3 size, CafeHotspotKind kind, int idx)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;

        var bc = go.AddComponent<BoxCollider>();
        bc.size = size;
        go.AddComponent<XRSimpleInteractable>();
        var hs = go.AddComponent<CafeHotspot>();
        hs.kind = kind;
        hs.index = idx;
        return go;
    }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__ChainCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 300f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderType = CameraRenderType.Base;

        int W = 1100, H = 720;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        log.AppendLine("shot " + name);
    }
}
