using UnityEditor;
using UnityEngine;
using System.IO;

[InitializeOnLoad]
public static class DpCameraShot
{
    const string MarkerPath = "Assets/Store/.dp_shot_v3";

    static DpCameraShot() { EditorApplication.delayCall += Run; }

    static void Run()
    {
        if (File.Exists(MarkerPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Run; return; }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== DpCameraShot ===");

        var go = GameObject.Find("PROP_Deadpool_Ornament");
        sb.AppendLine("found=" + (go != null));

        // 1) 顾客视角看收银台
        Shoot(new Vector3(-1.88f, 1.32f, -0.90f), new Vector3(-2.73f, 1.05f, -0.88f), 44f,
              @"D:\CS423期末项目资源\06_Preview\dp_unity_01_台面.png", 1200, 900);

        // 2) 死侍近景
        Shoot(new Vector3(-2.42f, 1.14f, -0.99f), new Vector3(-2.78f, 1.07f, -0.99f), 30f,
              @"D:\CS423期末项目资源\06_Preview\dp_unity_02_近景.png", 1000, 1000);

        // 3) 侧上方俯视，看与机甲的相对关系
        Shoot(new Vector3(-2.28f, 1.58f, -0.45f), new Vector3(-2.66f, 1.03f, -0.88f), 42f,
              @"D:\CS423期末项目资源\06_Preview\dp_unity_03_并排.png", 1200, 900);

        File.WriteAllText(MarkerPath, "done");
        sb.AppendLine("DONE");
        File.WriteAllText(@"D:\CS423期末项目资源\06_Preview\dp_shot_log.txt", sb.ToString());
        Debug.Log(sb.ToString());
    }

    static void Shoot(Vector3 pos, Vector3 look, float fov, string path, int w, int h)
    {
        var camGo = new GameObject("__dp_shot_cam");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 60f;
        camGo.transform.position = pos;
        camGo.transform.LookAt(look);

        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camGo);
        Debug.Log("[DP shot] " + path);
    }
}
