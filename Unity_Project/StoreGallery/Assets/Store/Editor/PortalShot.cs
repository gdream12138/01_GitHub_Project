using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// CS423 融合工程 —— 传送门验收截图（一次性）
[InitializeOnLoad]
public static class PortalShot
{
    const string StoreScene = "Assets/Store/Scenes/Store.unity";
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.portal_shot";
    const string Dir = @"D:\CS423期末项目资源\06_Preview\";
    const string Report = Dir + "portal_shot.txt";

    static readonly StringBuilder log = new StringBuilder();

    static PortalShot()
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
            Debug.LogError("[CS423] PortalShot 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 传送门验收图 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        Directory.CreateDirectory(Dir);

        var store = EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);
        Shoot("portal_01_街上看画廊门面.png", new Vector3(3.40f, 1.65f, -8.60f), new Vector3(3.40f, 1.35f, -12.80f), 55f);
        Shoot("portal_02_走到门前.png", new Vector3(3.40f, 1.60f, -11.60f), new Vector3(3.40f, 1.30f, -13.18f), 55f);
        Shoot("portal_03_回店落点视角.png", new Vector3(3.40f, 1.65f, -11.95f), new Vector3(0.90f, 1.20f, -3.00f), 65f);
        log.AppendLine("便利店 3 张完成");

        var gal = EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);
        Shoot("portal_04_画廊门外观.png", new Vector3(-1.40f, 0.20f, -6.20f), new Vector3(-1.40f, -0.20f, -2.70f), 60f);
        Shoot("portal_05_画廊进门落点.png", new Vector3(-1.40f, 0.14f, -1.90f), new Vector3(-1.40f, -0.30f, 4.00f), 60f);
        Shoot("portal_06_画廊俯看门.png", new Vector3(-1.40f, 6.00f, -8.00f), new Vector3(-1.40f, -1.30f, -2.20f), 55f);
        log.AppendLine("画廊 3 张完成");

        EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 传送门验收图完成");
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
