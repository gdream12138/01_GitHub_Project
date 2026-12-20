// CS423 便利店 —— 口香糖与门口篮筐的 Unity 预览图
// 临时相机渲染到 RenderTexture 再存 PNG，不依赖窗口截图
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class NewPropsShot
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_props_shot";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;
    static double deadline;

    static NewPropsShot()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/渲染新道具预览")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        Run();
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
        if (GameObject.Find("Store_FrontProps_Set") == null) return;

        EditorApplication.update -= Poll;
        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 新道具预览出错: " + e);
        }
    }

    static void Run()
    {
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

        // Blender (bx, by, bz) -> Unity (-bx, bz, -by)
        Shoot("unity_props_01_口香糖近景.png",
              new Vector3(-1.86f, 1.24f, -1.58f),
              new Vector3(-2.49f, 1.03f, -1.62f), 26f);

        Shoot("unity_props_02_门口篮筐堆.png",
              new Vector3(1.28f, 1.42f, -1.48f),
              new Vector3(2.30f, 0.34f, -2.50f), 42f);

        Shoot("unity_props_03_门外看进门.png",
              new Vector3(0.55f, 1.62f, -3.55f),
              new Vector3(2.25f, 0.45f, -2.45f), 50f);

        Debug.Log("[CS423] 新道具预览图已输出到 " + OutDir);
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
// touch 2026-12-09 15:28
