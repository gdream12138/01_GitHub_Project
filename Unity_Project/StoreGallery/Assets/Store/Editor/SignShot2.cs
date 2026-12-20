// 只渲关灯态（含底板压暗），跑完恢复
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class SignShot2
{
    const string Marker = "Assets/Store/.sign_shot_v2";
    const string Report = @"D:\CS423期末项目资源\06_Preview\sign_shot2.txt";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";

    static SignShot2() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { File.WriteAllText(Report, "FAILED\n" + e); Debug.LogError("[SIGN-SHOT2] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var box = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Facade_SignBox.mat");
        var logo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Facade_Logo_Emissive.mat");
        var boxBase = box.GetColor("_BaseColor");
        var logoBase = logo.GetColor("_BaseColor");

        var signR = GameObject.Find("SM_Facade_Sign").GetComponent<Renderer>();
        Bounds b = signR.bounds;
        var lgs = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                        .Where(l => l.name.Contains("Panel")).ToArray();
        float amb = RenderSettings.ambientIntensity;

        foreach (var l in lgs) l.enabled = false;
        RenderSettings.ambientIntensity = amb * 0.22f;
        box.SetColor("_EmissionColor", Color.black);
        box.SetColor("_BaseColor", boxBase * 0.35f);
        logo.SetColor("_EmissionColor", Color.black);
        logo.SetColor("_BaseColor", logoBase * 0.35f);
        DynamicGI.UpdateEnvironment();

        Shot(sb, "sign_v3_01_关灯_正面", b.center + new Vector3(0f, -0.35f, -8.6f), b.center, 40f);

        foreach (var l in lgs) l.enabled = true;
        RenderSettings.ambientIntensity = amb;
        box.SetColor("_EmissionColor", new Color(1.14f, 1.34f, 1.54f));
        box.SetColor("_BaseColor", boxBase);
        logo.SetColor("_EmissionColor", new Color(0.05f, 0.55f, 0.50f));
        logo.SetColor("_BaseColor", logoBase);
        DynamicGI.UpdateEnvironment();
        sb.AppendLine("已恢复");
        File.WriteAllText(Report, sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__SignShot2Cam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.03f;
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
        File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        sb.AppendLine("shot " + name);
    }
}
