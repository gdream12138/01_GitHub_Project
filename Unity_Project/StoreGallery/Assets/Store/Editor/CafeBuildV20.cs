// 一次性：回到街道墙色做最终版 + 交付图（v20）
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
public static class CafeBuildV20
{
    const string Marker = "Assets/Store/.cafe_build_v20";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV20() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v20"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v20_error.txt"), e.ToString()); Debug.LogError("[CAFE-V20] " + e); }
    }

    static void SetC(string n, Color c, float sm)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
        if (m == null) return;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", sm);
        EditorUtility.SetDirty(m);
    }

    static void Run()
    {
        var sb = new StringBuilder();
        SetC("M_Cafe_Facade", new Color(.505f, .482f, .442f, 1f), .22f);
        SetC("M_Cafe_Cornice", new Color(.575f, .552f, .512f, 1f), .20f);
        SetC("M_Cafe_BaseStone", new Color(.285f, .270f, .248f, 1f), .28f);
        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var root = GameObject.Find("CAFE_Root");
        var lp = GameObject.Find("CAFE_Lights");
        Light[] lights = lp != null ? lp.GetComponentsInChildren<Light>(true) : new Light[0];

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_ok_01_街道两店", new Vector3(-4.20f, 2.10f, -14.00f), new Vector3(-3.60f, 1.60f, -3.20f), 42f),
            ("cafe_ok_02_门面开灯", new Vector3(-7.05f, 1.75f,  -9.40f), new Vector3(-7.05f, 1.48f, -3.15f), 46f),
            ("cafe_ok_03_店内开灯", new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_ok_04_开关特写", new Vector3(-6.55f, 1.20f,  -2.05f), new Vector3(-6.28f, 1.08f, -3.09f), 42f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);

        // 关灯
        var savedL = lights.Select(l => l.enabled).ToArray();
        foreach (var l in lights) l.enabled = false;
        Renderer[] glows = new Renderer[0]; Color[] savedE = new Color[0];
        Renderer sign = null; Color se = Color.black, sb2 = Color.white;
        if (root != null)
        {
            glows = root.GetComponentsInChildren<Renderer>(true)
                .Where(x => x.name.Contains("LampShade") || x.name.Contains("SconceBody")
                         || x.name.Contains("RWallLamp") || x.name.Contains("Downlight")
                         || x.name == "SM_Cafe_OrderScreenUI" || x.name == "SM_Cafe_RegisterScreen"
                         || x.name == "SM_Cafe_ShelfLightStrip").ToArray();
            savedE = glows.Select(r => r.material.GetColor("_EmissionColor")).ToArray();
            foreach (var r in glows) r.material.SetColor("_EmissionColor", Color.black);
            sign = root.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name == "SM_Cafe_Sign");
            if (sign != null) { se = sign.material.GetColor("_EmissionColor"); sb2 = sign.material.GetColor("_BaseColor"); sign.material.SetColor("_EmissionColor", Color.black); sign.material.SetColor("_BaseColor", sb2 * .35f); }
        }
        Shot(sb, "cafe_ok_05_门面关灯", new Vector3(-7.05f, 1.75f, -9.40f), new Vector3(-7.05f, 1.48f, -3.15f), 46f);
        Shot(sb, "cafe_ok_06_店内关灯", new Vector3(-7.05f, 1.60f, -2.55f), new Vector3(-7.05f, 1.30f, 2.60f), 62f);
        for (int i = 0; i < lights.Length; i++) lights[i].enabled = savedL[i];
        for (int i = 0; i < glows.Length; i++) glows[i].material.SetColor("_EmissionColor", savedE[i]);
        if (sign != null) { sign.material.SetColor("_EmissionColor", se); sign.material.SetColor("_BaseColor", sb2); }

        File.WriteAllText(Path.Combine(Dir, "cafe_build_v20.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam20");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 300f;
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
