using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// CS423 融合工程 —— 定位"用户截图里的那扇门"（一次性）
[InitializeOnLoad]
public static class GalleryDoorProbe
{
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.gallery_door_probe";
    const string Dir = @"D:\CS423期末项目资源\06_Preview\";
    const string Report = Dir + "gallery_door_probe.txt";

    static readonly StringBuilder log = new StringBuilder();

    static GalleryDoorProbe()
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
            Debug.LogError("[CS423] GalleryDoorProbe 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 画廊门位勘察 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        var gal = EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);

        log.AppendLine("---- 名字含 door 的对象 ----");
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string n = t.name.ToLowerInvariant();
            if (!n.Contains("door")) continue;
            var r = t.GetComponent<Renderer>();
            string b = r != null ? (" center=" + r.bounds.center.ToString("F2") + " size=" + r.bounds.size.ToString("F2")) : " 无渲染体";
            log.AppendLine("  " + t.name + "  pos=" + t.position.ToString("F2") + b +
                           "  父=" + (t.parent != null ? t.parent.name : "-"));
        }

        log.AppendLine("---- 画作位置（找那两幅狗） ----");
        var paints = UnityEngine.Object.FindObjectsByType<PaintingItem>(FindObjectsInactive.Include);
        log.AppendLine("  PaintingItem 共 " + paints.Length + " 个");
        var rows = new List<string>();
        foreach (var p in paints)
        {
            var r = p.GetComponentInChildren<Renderer>();
            Vector3 c = r != null ? r.bounds.center : p.transform.position;
            rows.Add(c.ToString("F2") + "  " + p.name);
        }
        rows.Sort();
        foreach (var s in rows) log.AppendLine("  " + s);

        // 从厅内朝 z=-2.70 那扇门看
        Shoot("door_probe_01_厅内3m.png", new Vector3(-1.40f, 0.14f, 0.60f), new Vector3(-1.40f, 0.00f, -2.70f), 60f);
        Shoot("door_probe_02_厅内2m.png", new Vector3(-1.40f, 0.14f, -0.80f), new Vector3(-1.40f, 0.00f, -2.70f), 60f);
        Shoot("door_probe_03_偏右看门.png", new Vector3(0.80f, 0.14f, 0.30f), new Vector3(-1.40f, 0.10f, -2.70f), 60f);

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 画廊门位勘察完成");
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
