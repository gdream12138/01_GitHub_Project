// 只渲染：招牌开灯 / 关灯两态对比（临时改自发光，跑完恢复基值）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SignShot
{
    const string Marker = "Assets/Store/.sign_shot_v1";
    const string Report = @"D:\CS423期末项目资源\06_Preview\sign_shot.txt";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";

    static SignShot() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { File.WriteAllText(Report, "FAILED\n" + e); Debug.LogError("[SIGN-SHOT] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var ls = Object.FindObjectsByType<LightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        var signGo = GameObject.Find("SM_Facade_Sign");
        if (signGo == null) { sb.AppendLine("找不到招牌"); return; }
        var signR = signGo.GetComponent<Renderer>();
        Bounds b = signR.bounds;

        var mats = new[] { "M_Facade_SignBox", "M_Facade_Logo_Emissive" }
            .Select(n => AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/" + n + ".mat"))
            .Where(m => m != null).ToArray();
        var baseCols = mats.Select(m => m.GetColor("_EmissionColor")).ToArray();
        var panelLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                                .Where(l => l.name.Contains("Panel")).ToArray();
        float amb = RenderSettings.ambientIntensity;

        // 开灯：基值 × 2.2（与 LightSwitch.emissionPower 一致）
        for (int i = 0; i < mats.Length; i++) mats[i].SetColor("_EmissionColor", baseCols[i] * 2.2f);
        DynamicGI.UpdateEnvironment();
        Shot(sb, "sign_final_01_开灯_正面", b.center + new Vector3(0f, -0.35f, -8.6f), b.center, 40f);
        Shot(sb, "sign_final_02_开灯_门口", b.center + new Vector3(0f, -1.0f, -2.3f), b.center, 32f);
        Shot(sb, "sign_final_03_开灯_街道侧", b.center + new Vector3(5.0f, -0.9f, -6.5f), b.center, 40f);

        // 关灯
        foreach (var l in panelLights) l.enabled = false;
        RenderSettings.ambientIntensity = amb * 0.22f;
        foreach (var m in mats) m.SetColor("_EmissionColor", Color.black);
        DynamicGI.UpdateEnvironment();
        Shot(sb, "sign_final_04_关灯_正面", b.center + new Vector3(0f, -0.35f, -8.6f), b.center, 40f);

        // 恢复
        foreach (var l in panelLights) l.enabled = true;
        RenderSettings.ambientIntensity = amb;
        for (int i = 0; i < mats.Length; i++) mats[i].SetColor("_EmissionColor", baseCols[i]);
        DynamicGI.UpdateEnvironment();
        sb.AppendLine("已恢复开灯基值");
        File.WriteAllText(Report, sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__SignShotCam");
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
