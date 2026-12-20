// 一次性：用 UniversalAdditionalCameraData 正确出图（v5）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeShotV5
{
    const string Marker = "Assets/Store/.cafe_shot_v5";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";

    static CafeShotV5() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v5"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_shot_v5_error.txt"), e.ToString()); Debug.LogError("[CAFE-SHOT5] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_u5_01_街道正视", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f),
            ("cafe_u5_02_门口",     new Vector3(-7.05f, 1.60f,  -6.20f), new Vector3(-7.05f, 1.45f, -3.15f), 50f),
            ("cafe_u5_03_门口向内", new Vector3(-7.15f, 1.60f,  -3.30f), new Vector3(-7.15f, 1.30f,  2.40f), 62f),
            ("cafe_u5_04_吧台近景", new Vector3(-7.00f, 1.55f,   1.05f), new Vector3(-6.95f, 1.05f,  3.70f), 60f),
            ("cafe_u5_05_座位区",   new Vector3(-6.35f, 1.60f,  -2.30f), new Vector3(-8.20f, 0.85f,  1.20f), 62f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);
        File.WriteAllText(Path.Combine(Dir, "cafe_shot_v5.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam");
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
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        sb.AppendLine("shot " + name);
    }
}
