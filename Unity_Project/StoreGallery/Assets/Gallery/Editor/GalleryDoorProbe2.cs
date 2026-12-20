using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// CS423 融合工程 —— 确认 GardenDoor 是否为截图那扇门（一次性）
[InitializeOnLoad]
public static class GalleryDoorProbe2
{
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.gallery_door_probe2";
    const string Dir = @"D:\CS423期末项目资源\06_Preview\";
    const string Report = Dir + "gallery_door_probe2.txt";

    static readonly StringBuilder log = new StringBuilder();

    static GalleryDoorProbe2()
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
            Debug.LogError("[CS423] GalleryDoorProbe2 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== GardenDoor 确认 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);

        // 门叶朝东（+X），从厅内往西看
        Shoot("gdoor_01_正面3m.png", new Vector3(-19.30f, 0.14f, 0.62f), new Vector3(-22.30f, -0.20f, 0.62f), 60f);
        Shoot("gdoor_02_正面2m.png", new Vector3(-20.30f, 0.14f, 0.62f), new Vector3(-22.30f, -0.20f, 0.62f), 60f);
        Shoot("gdoor_03_退远看.png", new Vector3(-16.50f, 0.60f, 0.62f), new Vector3(-22.30f, -0.40f, 0.62f), 60f);
        Shoot("gdoor_04_门内侧地高.png", new Vector3(-20.00f, 0.14f, 0.70f), new Vector3(-22.40f, -0.60f, 0.70f), 75f);

        // 地面高度探测：从门上方向下打射线
        foreach (var p in new[] {
            new Vector3(-20.00f, 2.00f, 0.62f), new Vector3(-20.60f, 2.00f, 0.62f),
            new Vector3(-21.20f, 2.00f, 0.62f), new Vector3(-21.60f, 2.00f, 0.62f),
            new Vector3(-22.60f, 2.00f, 0.62f) })
        {
            if (Physics.Raycast(p, Vector3.down, out var hit, 10f))
                log.AppendLine("地面探测 " + p.ToString("F2") + " 命中 " + hit.collider.name + " y=" + hit.point.y.ToString("F2"));
            else
                log.AppendLine("地面探测 " + p.ToString("F2") + " 未命中");
        }

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] GardenDoor 确认完成");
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
