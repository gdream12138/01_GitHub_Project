// CS423 —— 室内外光照分层
// 问题：室外加的平行光把店内地面也照爆了（光穿墙进屋，不真实）。
// 做法：把店内对象整体放到 Layer 9（Indoor），两盏室外平行光只照 Indoor 以外的层；
//       店内的点光源/自发光保持原样，于是室内是店里的灯、室外是日光，对比正确。
// 菜单 Tools/CS423/室内外光照分层
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class IndoorLayer
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_indoor_layer";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int IndoorLayerIndex = 9;
    const int W = 1600, H = 1000;
    static double deadline;

    static IndoorLayer()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 900.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/室内外光照分层")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 分层失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        if (GameObject.Find("Store_Street_Set") == null) return;

        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 分层出错: " + e); }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();

        // ---------- 1) 室内对象归到 Layer 9 ----------
        int moved = 0;
        foreach (var name in new[] { "Store", "Store_Counter_Set", "Checkout_Interact" })
        {
            var root = GameObject.Find(name);
            if (root == null) { Debug.LogWarning("[CS423] 找不到 " + name); continue; }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = IndoorLayerIndex;
                moved++;
            }
            Debug.Log("[CS423] " + name + " 及子物体已归入 Indoor 层");
        }
        Debug.Log("[CS423] 归入室内的对象数 " + moved);

        // ---------- 2) 室外平行光只照室外 ----------
        int outdoorMask = ~(1 << IndoorLayerIndex);
        foreach (var n in new[] { "LGT_Sun", "LGT_Fill" })
        {
            var go = GameObject.Find(n);
            if (go == null) { Debug.LogWarning("[CS423] 找不到 " + n); continue; }
            var l = go.GetComponent<Light>();
            if (l != null)
            {
                l.cullingMask = outdoorMask;
                Debug.Log("[CS423] " + n + " 只照室外层");
            }
        }
        var sun = GameObject.Find("LGT_Sun");
        if (sun != null)
        {
            var l = sun.GetComponent<Light>();
            if (l != null) l.intensity = 1.05f;
        }

        // ---------- 3) 相机必须看得到 Indoor 层 ----------
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            cam.cullingMask = ~0;
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        // ---------- 4) 重拍 ----------
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
        Shoot("unity_street_01_街上回望店铺.png", new Vector3(1.2f, 1.58f, -9.6f), new Vector3(1.0f, 1.20f, -3.0f), 42f);
        Shoot("unity_street_04_门口向外.png", new Vector3(0.9f, 1.62f, -3.90f), new Vector3(3.4f, 1.05f, -12.6f), 48f);
        Shoot("unity_street_02_斜看门面.png", new Vector3(8.5f, 1.66f, -5.2f), new Vector3(-0.6f, 1.35f, -3.0f), 44f);
        // 店内视角：确认室内没有被室外光打爆
        Shoot("unity_street_05_店内看门外.png", new Vector3(1.6f, 1.60f, 1.20f), new Vector3(0.9f, 1.10f, -6.0f), 46f);

        Debug.Log("[CS423] 室内外光照分层完成");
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
        cam.farClipPlane = 90f;
        cam.clearFlags = CameraClearFlags.Skybox;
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
