// 一次性脚本：灯光亮度三档对比（临时改值渲染后恢复）
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class LightTune
{
    const string Marker = "Assets/Store/.light_tune_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string PanelMat = "Assets/Store/Materials/M_LightPanel_Diffuser.mat";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\light_tune_log.txt";

    static LightTune() { EditorApplication.delayCall += TryRun; }
    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[LightTune] " + s); }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        if (File.Exists(LogPath)) File.Delete(LogPath);
        try
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) { Log("非 Store 场景"); return; }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(PanelMat);
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var panels = lights.Where(l => l.name.Contains("Panel")).ToArray();
            var sun = lights.FirstOrDefault(l => l.name.Contains("Sun"));
            var fill = lights.FirstOrDefault(l => l.name.Contains("Fill"));
            Log($"灯板点光 {panels.Length} 个 / Sun {(sun ? sun.intensity : -1):F2} / Fill {(fill ? fill.intensity : -1):F2}");

            float origEmis = 1.3f;
            float[] origPanel = panels.Select(p => p.intensity).ToArray();
            float origAmb = RenderSettings.ambientIntensity;
            float origSun = sun ? sun.intensity : 0f;
            float origFill = fill ? fill.intensity : 0f;
            Log($"原始: emis={origEmis} panel={string.Join(",", origPanel)} ambient={origAmb:F2} sun={origSun:F2} fill={origFill:F2}");

            // B: 灯板 0.9 + 点光 1.6
            Apply(mat, panels, 0.9f, 1.6f, origAmb);
            Shoot("light_B_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.55f, 1.75f, 2.60f), 62f);

            // C: B + 环境光 0.65
            Apply(mat, panels, 0.9f, 1.6f, 0.65f);
            Shoot("light_C_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.55f, 1.75f, 2.60f), 62f);

            // D: 只降环境光
            Apply(mat, panels, 1.3f, 2.2f, 0.65f);
            Shoot("light_D_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.55f, 1.75f, 2.60f), 62f);

            // 恢复
            Apply(mat, panels, origEmis, 0f, origAmb);
            for (int i = 0; i < panels.Length; i++) panels[i].intensity = origPanel[i];
            if (sun) sun.intensity = origSun;
            if (fill) fill.intensity = origFill;
            RenderSettings.ambientIntensity = origAmb;
            Log("已恢复原始值");
            Log("DONE");
        }
        catch (System.Exception e) { Log("FAILED: " + e); }
    }

    static void Apply(Material mat, Light[] panels, float emis, float panelInt, float amb)
    {
        mat.SetColor("_EmissionColor", new Color(1.0f, 0.97f, 0.92f) * emis);
        mat.EnableKeyword("_EMISSION");
        foreach (var p in panels) if (panelInt > 0f) p.intensity = panelInt;
        RenderSettings.ambientIntensity = amb;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        DynamicGI.UpdateEnvironment();
    }

    static void Shoot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__LightTuneCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 200f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderType = CameraRenderType.Base;
        int w = 1100, h = 720;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        Log("shot " + name);
    }
}
