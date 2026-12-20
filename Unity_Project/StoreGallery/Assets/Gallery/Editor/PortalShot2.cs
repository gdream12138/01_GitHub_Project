using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// CS423 融合工程 —— 新出生点验收图（一次性）
[InitializeOnLoad]
public static class PortalShot2
{
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.portal_shot2";
    const string Dir = @"D:\CS423期末项目资源\06_Preview\";
    const string Report = Dir + "portal_shot2.txt";

    static readonly StringBuilder log = new StringBuilder();

    static PortalShot2()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.update -= Tick;
            EditorApplication.delayCall += () => EditorApplication.update += Tick;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.timeSinceStartup < 8.0) return;

        EditorApplication.update -= Tick;
        try { Run(); }
        catch (Exception e)
        {
            log.AppendLine("异常: " + e);
            File.WriteAllText(Report, log.ToString());
            Debug.LogError("[CS423] PortalShot2 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 新出生点验收图 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);

        // 出生点眼高 = 地板 -1.47 + 1.60
        Shoot("portal_new_01_进门所见.png", new Vector3(-20.60f, 0.16f, 0.62f), new Vector3(-15.00f, -0.10f, 0.62f), 62f);
        Shoot("portal_new_02_回望门.png", new Vector3(-20.60f, 0.16f, 0.62f), new Vector3(-22.30f, -0.40f, 0.62f), 62f);
        Shoot("portal_new_03_侧看门与落点.png", new Vector3(-19.20f, 0.90f, 3.60f), new Vector3(-21.60f, -1.10f, 0.62f), 60f);

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 新出生点验收图完成");
    }

    static void Shoot(string file, Vector3 pos, Vector3 target, float vfov)
    {
        var go = new GameObject("__tempcam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = vfov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.Skybox;
        go.transform.position = pos;
        go.transform.LookAt(target);

        const int W = 1600, H = 1000;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(Dir + file, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        log.AppendLine("  出图 " + file);
    }
}
