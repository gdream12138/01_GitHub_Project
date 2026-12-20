// 一次性：移除原街道"隔壁店铺"卷帘门套件 + 重新出图（v7）
using System.Collections.Generic;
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
public static class CafeBuildV7
{
    const string Marker = "Assets/Store/.cafe_build_v7";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";

    static CafeBuildV7() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v7"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v7_error.txt"), e.ToString()); Debug.LogError("[CAFE-V7] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var street = GameObject.Find("Store_Street_Set");
        var hidden = new List<string>();
        foreach (var t in street.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("SM_Shop_SelfR1")) continue;
            if (t.gameObject == street) continue;
            if (!t.gameObject.activeSelf) continue;
            t.gameObject.SetActive(false);
            hidden.Add(t.name);
        }
        sb.AppendLine("禁用原隔壁店铺件: " + hidden.Count);
        foreach (var h in hidden) sb.AppendLine("  - " + h);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_u7_01_街道正视", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f),
            ("cafe_u7_02_门口",     new Vector3(-7.05f, 1.60f,  -6.00f), new Vector3(-7.05f, 1.45f, -3.15f), 50f),
            ("cafe_u7_03_店内纵深", new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_u7_04_吧台近景", new Vector3(-7.00f, 1.55f,   1.05f), new Vector3(-6.95f, 1.05f,  3.70f), 60f),
            ("cafe_u7_05_座位区",   new Vector3(-6.35f, 1.60f,  -2.30f), new Vector3(-8.20f, 0.85f,  1.20f), 62f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);
        File.WriteAllText(Path.Combine(Dir, "cafe_build_v7.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam7");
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
