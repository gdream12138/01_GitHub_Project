// 一次性脚本：把灯板自发光强度从 2.2 调到 1.3，重出预览
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class CeilingTune
{
    const string Marker = "Assets/Store/.ceiling_tune_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string PanelMat = "Assets/Store/Materials/M_LightPanel_Diffuser.mat";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\ceiling_tune_log.txt";

    static CeilingTune() { EditorApplication.delayCall += TryRun; }
    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[CeilTune] " + s); }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        File.Delete(LogPath);
        try
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) { Log("非 Store 场景"); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PanelMat);
            if (mat == null) { Log("材质不存在"); return; }
            mat.SetColor("_EmissionColor", new Color(1.0f, 0.97f, 0.92f) * 1.3f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            Log("自发光强度 -> 1.3");

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Shoot("ceil_unity_04_仰视_调光", new Vector3(0.8f, 1.45f, 1.9f), new Vector3(-1.2f, 2.75f, -1.0f), 40f);
            Shoot("ceil_unity_05_门口向内_调光", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.55f, 1.75f, 2.60f), 62f);
            Shoot("ceil_unity_06_卖场广角_调光", new Vector3(3.0f, 1.55f, 2.60f), new Vector3(-2.2f, 1.10f, -2.4f), 62f);
            Log("DONE");
        }
        catch (System.Exception e) { Log("FAILED: " + e); }
    }

    static void Shoot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CeilTuneCam");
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
