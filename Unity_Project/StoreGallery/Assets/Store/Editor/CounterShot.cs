// CS423 便利店 —— Unity 内渲染收银台预览图
// 不依赖窗口截图：临时相机渲染到 RenderTexture 再存 PNG
// 菜单 Tools/CS423/渲染收银台预览；首次保存脚本后自动跑一次
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CounterShot
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_shot";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;
    static int attempts;
    static double deadline;

    static CounterShot()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/渲染收银台预览")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 预览渲染失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker))
        {
            EditorApplication.update -= Poll;
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;

        EditorApplication.update -= Poll;
        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 预览渲染出错: " + e);
        }
    }

    static void Run()
    {
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

        // 相机位：Blender (x, y, z) -> Unity (x, z, -y)
        Shoot("unity_counter_01_顾客近景.png",
              new Vector3(1.58f, 1.46f, -0.50f),
              new Vector3(2.74f, 0.96f, -1.55f), 41f);

        Shoot("unity_counter_02_店内中景.png",
              new Vector3(0.90f, 1.62f, -0.20f),
              new Vector3(2.75f, 0.80f, -1.60f), 36f);

        Shoot("unity_counter_03_员工侧.png",
              new Vector3(3.90f, 1.68f, -0.15f),
              new Vector3(3.30f, 0.60f, -1.70f), 40f);

        Debug.Log("[CS423] Unity 预览图已输出到 " + OutDir);
    }

    static void Shoot(string file, Vector3 pos, Vector3 target, float vfov)
    {
        var go = new GameObject("ShotCam_Temp");
        SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(target);
        cam.fieldOfView = vfov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);
        cam.cullingMask = ~0;

        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;

        File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
    }
}
