// 把招牌开灯态写进材质（倍率 1），并渲染开/关对比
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
public static class SignTune
{
    const string Marker = "Assets/Store/.sign_tune_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Report = @"D:\CS423期末项目资源\06_Preview\sign_tune.txt";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";

    static SignTune() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { File.WriteAllText(Report, "FAILED\n" + e); Debug.LogError("[SIGN-TUNE] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();

        var box = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Facade_SignBox.mat");
        var logo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Facade_Logo_Emissive.mat");
        box.SetColor("_EmissionColor", new Color(1.14f, 1.34f, 1.54f));
        box.EnableKeyword("_EMISSION");
        logo.SetColor("_EmissionColor", new Color(0.05f, 0.55f, 0.50f));
        logo.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(box); EditorUtility.SetDirty(logo);
        sb.AppendLine("材质改为开灯态：灯箱 (1.14,1.34,1.54) / 标记 (0.05,0.55,0.50)");

        var ls = Object.FindObjectsByType<LightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (ls != null)
        {
            ls.signEmissionPower = 1f;
            EditorUtility.SetDirty(ls);
            sb.AppendLine($"灯开关：emissionPower={ls.emissionPower} signEmissionPower={ls.signEmissionPower} signs={ls.signs.Length}");
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        sb.AppendLine("场景已保存");

        var signR = GameObject.Find("SM_Facade_Sign").GetComponent<Renderer>();
        Bounds b = signR.bounds;
        var lgs = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                        .Where(l => l.name.Contains("Panel")).ToArray();
        float amb = RenderSettings.ambientIntensity;

        Shot(sb, "sign_v2_01_开灯_正面", b.center + new Vector3(0f, -0.35f, -8.6f), b.center, 40f);
        Shot(sb, "sign_v2_02_开灯_门口", b.center + new Vector3(0f, -1.05f, -2.4f), b.center, 32f);

        foreach (var l in lgs) l.enabled = false;
        RenderSettings.ambientIntensity = amb * 0.22f;
        box.SetColor("_EmissionColor", Color.black);
        logo.SetColor("_EmissionColor", Color.black);
        DynamicGI.UpdateEnvironment();
        Shot(sb, "sign_v2_03_关灯_正面", b.center + new Vector3(0f, -0.35f, -8.6f), b.center, 40f);

        foreach (var l in lgs) l.enabled = true;
        RenderSettings.ambientIntensity = amb;
        box.SetColor("_EmissionColor", new Color(1.14f, 1.34f, 1.54f));
        logo.SetColor("_EmissionColor", new Color(0.05f, 0.55f, 0.50f));
        DynamicGI.UpdateEnvironment();
        sb.AppendLine("已恢复开灯态");

        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[SIGN-TUNE]\n" + sb);
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__SignTuneCam");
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
