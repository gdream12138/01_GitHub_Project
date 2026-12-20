// 一次性脚本：补齐"当前实际亮度"与更暗一档的对比图（渲染后恢复原值）
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class LightTune2
{
    const string Marker = "Assets/Store/.light_tune_v2";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string PanelMat = "Assets/Store/Materials/M_LightPanel_Diffuser.mat";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\light_tune_log2.txt";

    static LightTune2() { EditorApplication.delayCall += TryRun; }
    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[LightTune2] " + s); }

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
            float origAmb = RenderSettings.ambientIntensity;
            Log($"原始 ambient={origAmb:F2}, 点光={string.Join(",", panels.Select(p => p.intensity))}");

            // V1 = 场景真实现状（自发光 1.3 / 点光 2.2 / 环境光 1.0），环境探针刷新
            Apply(mat, panels, 1.3f, 2.2f, 1.0f);
            Shoot("light_V1_现状_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.55f, 1.75f, 2.60f), 62f);
            Shoot("light_V1_现状_卖场广角", new Vector3(3.0f, 1.55f, 2.60f), new Vector3(-2.2f, 1.10f, -2.4f), 62f);

            // V2 = 再暗一档：自发光 0.8 / 点光 1.5 / 环境光 0.5
            Apply(mat, panels, 0.8f, 1.5f, 0.5f);
            Shoot("light_V2_偏暗_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.55f, 1.75f, 2.60f), 62f);
            Shoot("light_V2_偏暗_卖场广角", new Vector3(3.0f, 1.55f, 2.60f), new Vector3(-2.2f, 1.10f, -2.4f), 62f);

            // 恢复
            Apply(mat, panels, 1.3f, 2.2f, origAmb);
            Log("已恢复");
            Log("DONE");
        }
        catch (System.Exception e) { Log("FAILED: " + e); }
    }

    static void Apply(Material mat, Light[] panels, float emis, float panelInt, float amb)
    {
        mat.SetColor("_EmissionColor", new Color(1.0f, 0.97f, 0.92f) * emis);
        mat.EnableKeyword("_EMISSION");
        foreach (var p in panels) p.intensity = panelInt;
        RenderSettings.ambientIntensity = amb;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        DynamicGI.UpdateEnvironment();
    }

    static void Shoot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__LightTune2Cam");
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
