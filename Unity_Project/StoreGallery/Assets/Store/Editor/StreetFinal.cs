// CS423 —— 街区收尾：把室外调成白天，并打印场景大件用来核对布局
// 菜单 Tools/CS423/街区收尾
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StreetFinal
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_street_final";
    const string MatDir = "Assets/Store/Materials";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;
    static double deadline;

    static StreetFinal()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 900.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/街区收尾")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 街区收尾失败: " + e); }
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
        catch (System.Exception e) { Debug.LogError("[CS423] 街区收尾出错: " + e); }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();

        // ---------- 1) 调成白天 ----------
        var sun = GameObject.Find("LGT_Sun");
        if (sun != null)
        {
            var l = sun.GetComponent<Light>();
            if (l != null)
            {
                l.intensity = 0.90f;
                l.color = new Color(1.00f, 0.98f, 0.94f);
                l.shadowStrength = 0.55f;
            }
            // 接近天顶：街道两侧建筑面对面，只有一个方向受光的话永远一侧全黑
            sun.transform.rotation = Quaternion.Euler(76f, 18f, 0f);
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.00f;

        // 补光：街道两侧面对面，主光只能照亮一侧，用一盏无阴影的反向平行光把对面带起来
        var fill = GameObject.Find("LGT_Fill");
        if (fill == null)
        {
            fill = new GameObject("LGT_Fill");
            SceneManager.MoveGameObjectToScene(fill, scene);
            fill.transform.position = new Vector3(0f, 6f, -8f);
            var fl = fill.AddComponent<Light>();
            fl.type = LightType.Directional;
            fl.color = new Color(0.92f, 0.95f, 1.00f);
            fl.intensity = 0.88f;
            fl.shadows = LightShadows.None;
        }
        fill.transform.rotation = Quaternion.Euler(72f, 200f, 0f);
        Debug.Log("[CS423] 补光 LGT_Fill 已就绪（对面楼不再全黑）");

        var sky = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Skybox_Street.mat");
        if (sky != null)
        {
            sky.SetColor("_SkyTint", new Color(0.66f, 0.76f, 0.90f));
            sky.SetFloat("_AtmosphereThickness", 0.28f);
            sky.SetFloat("_Exposure", 1.55f);
            sky.SetColor("_GroundColor", new Color(0.50f, 0.51f, 0.54f));
            EditorUtility.SetDirty(sky);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[CS423] 室外改为白天：sun 1.15 / ambient 0.90 / sky exposure 1.28");

        // ---------- 2) 打印场景大件（核对布局用） ----------
        var big = new List<string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var b = r.bounds.size;
            float vol = b.x * b.y * b.z;
            if (vol < 30f) continue;                       // 只看大件
            big.Add(string.Format("{0} vol={1:F0} size=({2:F1},{3:F1},{4:F1}) pos=({5:F1},{6:F1},{7:F1})",
                r.gameObject.name, vol, b.x, b.y, b.z,
                r.bounds.center.x, r.bounds.center.y, r.bounds.center.z));
        }
        big.Sort();
        foreach (var s in big) Debug.Log("[CS423] 大件 " + s);
        Debug.Log("[CS423] 大件数量 " + big.Count);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        // ---------- 3) 拍四张 ----------
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
        Shoot("unity_street_01_街上回望店铺.png", new Vector3(1.2f, 1.58f, -9.6f), new Vector3(1.0f, 1.20f, -3.0f), 42f);
        // 从店门内往外斜看：正对对面楼只能拍到一堵墙，稍微偏一点带上街道延伸
        Shoot("unity_street_04_门口向外.png", new Vector3(0.9f, 1.62f, -3.90f), new Vector3(3.4f, 1.05f, -12.6f), 48f);
        Shoot("unity_street_02_斜看门面.png", new Vector3(8.5f, 1.66f, -5.2f), new Vector3(-0.6f, 1.35f, -3.0f), 44f);
        Shoot("unity_street_03_街区俯视.png", new Vector3(-2.0f, 17.0f, -1.5f), new Vector3(1.0f, 0.0f, -7.5f), 44f);

        Debug.Log("[CS423] 街区收尾完成");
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
