// 一次性：店内补光（不能顶亮天花板）+ 缝墙接色 + 踢脚微调 + 开关重挂全部灯（v13）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeBuildV13
{
    const string Marker = "Assets/Store/.cafe_build_v13";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV13() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v13"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v13_error.txt"), e.ToString()); Debug.LogError("[CAFE-V13] " + e); }
    }

    static void SetMat(string name, Color c, float smooth)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
        if (m == null) return;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");
        var lp = GameObject.Find("CAFE_Lights");

        // 1. 墙/天花板回到正常亮度（靠补光而不是灯光硬顶）
        SetMat("M_Cafe_Ceiling", new Color(.88f, .875f, .855f, 1f), .10f);
        SetMat("M_Cafe_Wall", new Color(.85f, .835f, .795f, 1f), .16f);
        SetMat("M_Cafe_BaseStone", new Color(.34f, .33f, .315f, 1f), .28f);
        AssetDatabase.SaveAssets();
        sb.AppendLine("天花/墙恢复亮度");

        // 2. 补光：低功率点光照亮人眼高度，影子关掉，不轰天花板
        var fillParent = lp != null ? lp.transform : null;
        var fills = new (string name, Vector3 pos)[] {
            ("LGT_Cafe_Fill_1", new Vector3(-7.05f, 1.80f,  3.10f)),
            ("LGT_Cafe_Fill_2", new Vector3(-7.05f, 1.80f,  0.40f)),
            ("LGT_Cafe_Fill_3", new Vector3(-7.05f, 1.80f, -2.30f)),
        };
        foreach (var f in fills)
        {
            var t = lp != null ? lp.transform.Find(f.name) : null;
            if (t == null)
            {
                var go = new GameObject(f.name);
                if (fillParent != null) go.transform.SetParent(fillParent, false);
                t = go.transform;
            }
            t.position = f.pos;
            var l = t.GetComponent<Light>();
            if (l == null) l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, .88f, .74f);
            l.intensity = 1.7f;
            l.range = 4.6f;
            l.shadows = LightShadows.None;
        }
        sb.AppendLine("补光 3 盏（无影）");

        // 3. 缝墙接便利店墙面漆，别再一块深棕
        var seam = GameObject.Find("Store_Street_Set/SM_Block_SeamWall_Cafe");
        var paintMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Wall_Paint.mat");
        if (seam != null && paintMat != null)
        {
            seam.GetComponent<Renderer>().sharedMaterial = paintMat;
            sb.AppendLine("缝墙 -> M_Wall_Paint");
        }
        else sb.AppendLine("[警告] 缝墙或 M_Wall_Paint 缺失: seam=" + (seam != null));

        // 4. 踢脚压薄
        var facadeGrp = GameObject.Find("CAFE_FacadeTrim");
        if (facadeGrp != null)
        {
            var pl = facadeGrp.transform.Find("SM_Cafe_Plinth_L");
            if (pl != null) { pl.position = new Vector3(-8.45f, .125f, -3.175f); pl.localScale = new Vector3(1.20f, .25f, .05f); }
            var pr = facadeGrp.transform.Find("SM_Cafe_Plinth_R");
            if (pr != null) { pr.position = new Vector3(-5.725f, .125f, -3.175f); pr.localScale = new Vector3(1.45f, .25f, .05f); }
        }

        // 5. 开关重挂：把所有咖啡店灯都写进去
        var sw = GameObject.Find("CAFE_LightSwitch");
        Light[] lights = lp != null ? lp.GetComponentsInChildren<Light>(true) : new Light[0];
        if (sw != null)
        {
            var comp = sw.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "LightSwitch");
            if (comp != null)
            {
                var so = new SerializedObject(comp);
                var lpProp = so.FindProperty("lights");
                if (lpProp != null)
                {
                    lpProp.arraySize = lights.Length;
                    for (int i = 0; i < lights.Length; i++) lpProp.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
                }
                so.ApplyModifiedProperties();
                sb.AppendLine($"开关已重挂 {lights.Length} 盏灯");
            }
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_v13_01_街道正视", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f),
            ("cafe_v13_02_店内开灯", new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_v13_03_吧台近景", new Vector3(-7.00f, 1.55f,   1.05f), new Vector3(-6.95f, 1.05f,  3.70f), 60f),
            ("cafe_v13_04_座位区",   new Vector3(-6.35f, 1.60f,  -2.30f), new Vector3(-8.20f, 0.85f,  1.20f), 62f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);

        var saved = lights.Select(l => l.enabled).ToArray();
        foreach (var l in lights) l.enabled = false;
        Shot(sb, "cafe_v13_05_店内关灯", new Vector3(-7.05f, 1.60f, -2.55f), new Vector3(-7.05f, 1.30f, 2.60f), 62f);
        for (int i = 0; i < lights.Length; i++) lights[i].enabled = saved[i];

        File.WriteAllText(Path.Combine(Dir, "cafe_build_v13.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam13");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 300f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.renderType = CameraRenderType.Base;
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
        sb.AppendLine("shot " + name);
    }
}
