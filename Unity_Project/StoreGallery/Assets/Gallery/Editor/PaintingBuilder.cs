using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class PaintingBuilder
{
    const string RootName = "GalleryPaintings";
    const string TexDir = "Assets/Scenes/gallery/textures";
    const string MatDir = "Assets/Scenes/gallery/GeneratedMaterials";

    class Art
    {
        public string title, artist, tex;
        public Vector3 pos, normal;
    }

    static readonly Art[] Arts = new Art[]
    {
        new Art { title = "Eddie · 小狗", artist = "馆藏作品", tex = "Eddie Manual Bake.jpeg", pos = new Vector3(-17.21f, 0.16f, 3.39f), normal = new Vector3(-0.50f, 0f, -0.87f) },
        new Art { title = "Aston · 跑车", artist = "馆藏作品", tex = "aston manual bake.jpeg", pos = new Vector3(-15.98f, 0.16f, -1.07f), normal = new Vector3(-0.87f, 0f, 0.49f) },
        new Art { title = "The Boat · 小船", artist = "馆藏作品", tex = "boat manual bake.jpeg", pos = new Vector3(-19.97f, 0.16f, -2.55f), normal = new Vector3(0.36f, 0f, 0.93f) },
        new Art { title = "Jake · 肖像", artist = "馆藏作品", tex = "jake manual bake.jpeg", pos = new Vector3(-21.65f, 0.16f, 2.20f), normal = new Vector3(0.87f, 0f, -0.49f) },
        new Art { title = "Scarlett · 少女", artist = "馆藏作品", tex = "scarlett mannual bake.jpeg", pos = new Vector3(-18.25f, 0.16f, -2.71f), normal = new Vector3(-0.17f, 0f, 0.98f) },
        new Art { title = "Loveknot · 情结", artist = "馆藏作品", tex = "loveknot manual bake.jpeg", pos = new Vector3(-21.68f, 0.16f, -1.07f), normal = new Vector3(0.87f, 0f, 0.49f) },
        new Art { title = "Tess · 特丝", artist = "馆藏作品", tex = "tess manual baked.jpeg", pos = new Vector3(-10.60f, 0.16f, 1.21f), normal = new Vector3(0f, 0f, -1f) },
        new Art { title = "Seal · 海豹", artist = "馆藏作品", tex = "seal manual bake.jpeg", pos = new Vector3(-8.20f, 0.16f, 1.24f), normal = new Vector3(0f, 0f, -1f) },
    };

    [MenuItem("Tools/Build Paintings")]
    public static void Build()
    {
        var old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        foreach (var bp in Object.FindObjectsByType<Backpack>(FindObjectsSortMode.None))
            Object.DestroyImmediate(bp.gameObject);

        Directory.CreateDirectory(MatDir);
        var frameMat = MakeLit("PaintingFrame", new Color(0.23f, 0.14f, 0.07f), 0.25f, 0.5f);
        var bagMat = MakeLit("BackpackLeather", new Color(0.16f, 0.13f, 0.10f), 0.2f, 0.6f);

        var root = new GameObject(RootName);

        var backpack = BuildBackpack(root.transform, bagMat);
        AddProbeColliders();
        int count = 0;
        try
        {
            foreach (var a in Arts)
            {
                if (BuildArt(a, root.transform, frameMat, backpack, a.pos, a.normal)) count++;
            }
        }
        finally
        {
            RemoveProbeColliders();
        }

        // 扩建二层大厅并在其中挂画
        GalleryWing.Build();
        foreach (var s in GalleryWing.Spots)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(s.texPath);
            if (tex == null) { Debug.LogWarning("missing texture " + s.texPath); continue; }
            if (BuildArtCore(s.title, s.artist, tex, root.transform, frameMat, backpack, s.pos, s.normal)) count++;
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("PaintingBuilder built " + count + " paintings");
    }

    static bool BuildArt(Art a, Transform parent, Material frameMat, Backpack backpack, Vector3 wallPoint, Vector3 wallNormal)
    {
        string texPath = Path.Combine(TexDir, a.tex).Replace("\\", "/");
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null) { Debug.LogWarning("missing texture " + texPath); return false; }
        return BuildArtCore(a.title, a.artist, tex, parent, frameMat, backpack, wallPoint, wallNormal);
    }

    static bool BuildArtCore(string title, string artist, Texture2D tex, Transform parent, Material frameMat, Backpack backpack, Vector3 wallPoint, Vector3 wallNormal)
    {
        float w = 0.92f;
        float h = Mathf.Clamp(w * tex.height / Mathf.Max(1, tex.width), 0.62f, 1.32f);
        float bw = 0.07f;

        var artRoot = new GameObject("Painting_" + title);
        artRoot.transform.SetParent(parent, false);
        artRoot.transform.position = wallPoint + wallNormal * 0.03f;
        // 朝向墙面外法线（即朝向房间内部），这样可见的是画布 +Z 面，图案不会上下颠倒
        artRoot.transform.rotation = Quaternion.LookRotation(wallNormal, Vector3.up);

        // frame bars (stay on the wall)
        MakeBar("Frame_Top", artRoot.transform, frameMat, new Vector3(0f, h * 0.5f + bw * 0.5f, 0.015f), new Vector3(w + bw * 2f, bw, 0.055f));
        MakeBar("Frame_Bottom", artRoot.transform, frameMat, new Vector3(0f, -h * 0.5f - bw * 0.5f, 0.015f), new Vector3(w + bw * 2f, bw, 0.055f));
        MakeBar("Frame_Left", artRoot.transform, frameMat, new Vector3(-w * 0.5f - bw * 0.5f, 0f, 0.015f), new Vector3(bw, h, 0.055f));
        MakeBar("Frame_Right", artRoot.transform, frameMat, new Vector3(w * 0.5f + bw * 0.5f, 0f, 0.015f), new Vector3(bw, h, 0.055f));

        // the canvas itself is the grabbable painting
        var canvas = GameObject.CreatePrimitive(PrimitiveType.Cube);
        canvas.name = "Canvas_" + title;
        canvas.transform.SetParent(artRoot.transform, false);
        canvas.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        canvas.transform.localRotation = Quaternion.identity;
        canvas.transform.localScale = new Vector3(w, h, 0.022f);

        var mat = MakeUnlit("Painting_" + title, tex);
        var rend = canvas.GetComponent<Renderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var rb = canvas.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        var grab = canvas.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.trackPosition = true;
        grab.trackRotation = true;
        grab.throwOnDetach = false;

        var item = canvas.AddComponent<PaintingItem>();
        item.title = title;
        item.artist = artist;
        item.backpack = backpack;

        var label = MakeLabel(canvas.transform, new Vector3(0f, -(0.5f + 0.26f / h), 0f), title);
        label.transform.localScale = new Vector3(-0.001f / w, 0.001f / h, 1f);
        item.label = label;

        return true;
    }

    static readonly string[] ExistingArtNames = new string[]
    {
        "Eddie and horse", "boat", "aston manual bake", "jake and london eye", "scarlett frame",
        "Loveknot and tess", "SIMON AND JAKE", "weebo and tiggy", "seal 2", "end frame", "jakeframe",
        "horse and squirrel"
    };

    public static string Scan()
    {
        var sb = new System.Text.StringBuilder();
        AddProbeColliders();
        try
        {
            for (float x = -22f; x <= 2.01f; x += 1f)
            {
                foreach (int side in new int[] { 1, -1 })
                {
                    RaycastHit hit; string nm;
                    if (RayMesh(new Vector3(x, 0.16f, 0f), new Vector3(0f, 0f, side), out hit, out nm))
                    {
                        Vector3 n = hit.normal;
                        sb.Append("x=" + x.ToString("0.0") + " side=" + side + " z=" + hit.point.z.ToString("0.00") + " nz=" + n.z.ToString("0.00") + " nx=" + n.x.ToString("0.00") + " " + nm + "\n");
                    }
                    else sb.Append("x=" + x.ToString("0.0") + " side=" + side + " MISS\n");
                }
            }
        }
        finally { RemoveProbeColliders(); }
        return sb.ToString();
    }

    public static bool ProbeWall(float x, float side, out Vector3 point, out Vector3 normal)
    {
        point = Vector3.zero;
        normal = new Vector3(0f, 0f, -side);
        var probes = new float[] { 1.3f, 0.9f, 1.7f, 0.5f };
        foreach (float z in probes)
        {
            RaycastHit hit;
            string hitName;
            if (RayMesh(new Vector3(x, 0.16f, z * side), new Vector3(0f, 0f, side), out hit, out hitName))
            {
                string n = (hitName ?? "").ToLower();
                if (n.Contains("plant") || n.Contains("table") || n.Contains("bench") || n.Contains("vase")) continue;
                point = hit.point;
                normal = hit.normal;
                return true;
            }
        }
        return false;
    }

    static readonly System.Collections.Generic.List<MeshCollider> ProbeCols = new System.Collections.Generic.List<MeshCollider>();

    public static void AddProbeColliders()
    {
        RemoveProbeColliders();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (mf.sharedMesh == null) continue;
            if (mf.GetComponent<MeshRenderer>() == null) continue;
            var rootT = mf.transform.root;
            if (rootT != null && rootT.name == RootName) continue;
            if (rootT != null && (rootT.name.Contains("XR Origin") || rootT.name.Contains("XR Interaction Simulator"))) continue;
            string ln = mf.gameObject.name.ToLower();
            if (ln.Contains("vignette") || ln.Contains("canvas") || ln.Contains("ui")) continue;
            if (mf.GetComponentInParent<Canvas>() != null) continue;
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            ProbeCols.Add(mc);
        }
        Physics.SyncTransforms();
    }

    public static void RemoveProbeColliders()
    {
        foreach (var c in ProbeCols) if (c != null) Object.DestroyImmediate(c);
        ProbeCols.Clear();
    }

    public static bool RayMesh(Vector3 origin, Vector3 dir, out RaycastHit hit, out string hitName)
    {
        hit = default(RaycastHit);
        hitName = "";
        bool ok = Physics.Raycast(origin, dir, out hit, 60f);
        if (ok) hitName = hit.collider != null ? hit.collider.gameObject.name : "";
        return ok;
    }

    static Backpack BuildBackpack(Transform root, Material bagMat)
    {
        var rig = GameObject.Find("XR Origin Hands (XR Rig)");
        Transform target = rig != null ? rig.transform : root;

        var bag = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bag.name = "Backpack";
        bag.transform.SetParent(target, false);
        bag.transform.localPosition = new Vector3(0.24f, 0.72f, 0.02f);
        bag.transform.localRotation = Quaternion.Euler(0f, 18f, 8f);
        bag.transform.localScale = new Vector3(0.18f, 0.22f, 0.10f);
        bag.GetComponent<Renderer>().sharedMaterial = bagMat;

        var col = bag.GetComponent<BoxCollider>();
        col.isTrigger = true; // 背包只是外观，触发体，否则会和角色自身的 CharacterController 互相卡死

        var bp = bag.AddComponent<Backpack>();
        bp.anchor = bag.transform;

        if (Camera.main != null && Camera.main.GetComponent<PaintingHover>() == null)
            Camera.main.gameObject.AddComponent<PaintingHover>();
        if (Camera.main != null)
        {
            var kpc = Camera.main.GetComponent<KeyboardPaintingControls>();
            if (kpc == null) kpc = Camera.main.gameObject.AddComponent<KeyboardPaintingControls>();
            kpc.hover = Camera.main.GetComponent<PaintingHover>();
            kpc.holdDistance = 1.5f;
        }
        var hudParent = Camera.main != null ? Camera.main.transform : target;
        for (int i = hudParent.childCount - 1; i >= 0; i--)
        {
            var ch = hudParent.GetChild(i);
            if (ch.name == "Label" || ch.name.StartsWith("Label ("))
                Object.DestroyImmediate(ch.gameObject);
        }
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SimHei.ttf");
        var hud = WorldLabel.Create(hudParent, new Vector3(0.30f, -0.26f, 0.82f), 0.34f, 0.11f, 26, font, "背包: 0 件");
        hud.billboard = false;
        hud.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var ps = hudParent.lossyScale;
        hud.transform.localScale = new Vector3(-0.001f / (Mathf.Approximately(ps.x, 0f) ? 1f : ps.x), 0.001f / (Mathf.Approximately(ps.y, 0f) ? 1f : ps.y), 0.001f / (Mathf.Approximately(ps.z, 0f) ? 1f : ps.z));
        Debug.Log("HUD parent " + hudParent.name + " scale " + ps);

        // 背包明细面板（默认隐藏，按 B 打开）
        var panel = WorldLabel.Create(hudParent, new Vector3(-0.40f, 0.02f, 1.20f), 0.62f, 0.66f, 34, font, "背包");
        panel.text.alignment = TextAnchor.UpperLeft;
        panel.text.rectTransform.offsetMin = new Vector2(10f, 8f);
        panel.text.rectTransform.offsetMax = new Vector2(-10f, -8f);
        panel.billboard = false;
        panel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        panel.transform.localScale = new Vector3(-0.001f / (Mathf.Approximately(ps.x, 0f) ? 1f : ps.x), 0.001f / (Mathf.Approximately(ps.y, 0f) ? 1f : ps.y), 0.001f / (Mathf.Approximately(ps.z, 0f) ? 1f : ps.z));
        panel.gameObject.SetActive(false);

        bp.hud = hud;
        bp.panel = panel;
        return bp;
    }

    static void MakeBar(string name, Transform parent, Material mat, Vector3 localPos, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static WorldLabel MakeLabel(Transform parent, Vector3 localPos, string title)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SimHei.ttf");
        int len = title == null ? 0 : title.Length;
        int size = len > 10 ? 26 : (len > 7 ? 34 : 44);
        float hgt = len > 10 ? 0.24f : 0.20f;
        var wl = WorldLabel.Create(parent, localPos, 0.62f, hgt, size, font, "");
        wl.gameObject.SetActive(false);
        return wl;
    }

    static Material MakeUnlit(string name, Texture2D tex)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MakeLit(string name, Color c, float metallic, float smooth)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }
}