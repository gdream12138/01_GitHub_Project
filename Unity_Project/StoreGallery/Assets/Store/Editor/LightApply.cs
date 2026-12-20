// 一次性脚本：落地压暗这一档（灯板自发光 0.8 / 点光 1.5 / 环境光 0.5）并保存
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class LightApply
{
    const string Marker = "Assets/Store/.light_apply_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string PanelMat = "Assets/Store/Materials/M_LightPanel_Diffuser.mat";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\light_apply_log.txt";

    static LightApply() { EditorApplication.delayCall += TryRun; }
    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[LightApply] " + s); }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        if (File.Exists(LogPath)) File.Delete(LogPath);
        try
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) { Log("非 Store 场景"); return; }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(PanelMat);
            if (mat == null) { Log("灯板材质缺失"); return; }
            mat.SetColor("_EmissionColor", new Color(1.0f, 0.97f, 0.92f) * 0.8f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);

            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var panels = lights.Where(l => l.name.Contains("Panel")).ToArray();
            foreach (var p in panels)
            {
                Undo.RecordObject(p, "panel intensity");
                p.intensity = 1.5f;
                EditorUtility.SetDirty(p);
            }

            RenderSettings.ambientIntensity = 0.5f;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            DynamicGI.UpdateEnvironment();

            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Log($"已写盘: 灯板点光 {panels.Length} 盏 -> 1.5, ambient -> 0.5, emission -> 0.8");

            Shoot("ceil_final_01_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.55f, 1.75f, 2.60f), 62f);
            Shoot("ceil_final_02_卖场广角", new Vector3(3.0f, 1.55f, 2.60f), new Vector3(-2.2f, 1.10f, -2.4f), 62f);
            Shoot("ceil_final_03_仰视", new Vector3(0.8f, 1.45f, 1.9f), new Vector3(-1.2f, 2.75f, -1.0f), 40f);
            Shoot("ceil_final_04_收银台", new Vector3(-1.2f, 1.45f, 0.4f), new Vector3(-2.7f, 0.95f, -1.6f), 55f);
            Log("DONE");
        }
        catch (System.Exception e) { Log("FAILED: " + e); }
    }

    static void Shoot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__LightApplyCam");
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
