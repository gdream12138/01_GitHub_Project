// CS423 —— 街区观感校正
// 进 Unity 后室外整体过曝、店铺侧与对面楼明暗反差过大，这里统一校一遍：
// 1) 平行光降强度、转方向，让店铺立面与对面楼都有层次
// 2) 环境光降下来，天空盒换成更干净的配色
// 3) 打印街区全部材质名，按名逐个压亮度
// 4) 重拍三张验证图
// 菜单 Tools/CS423/街区观感校正
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StreetLightFix
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_street_fix";
    const string MatDir = "Assets/Store/Materials";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;
    static double deadline;

    static StreetLightFix()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 900.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/街区观感校正")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 街区校正失败: " + e); }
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
        if (GameObject.Find("Store_Street_Set") == null) return;   // 等街区先进场

        EditorApplication.update -= Poll;
        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CS423] 街区校正出错: " + e);
        }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();

        // ---------- 1) 平行光：压低强度，转到侧上方，避免只照一面 ----------
        var sun = GameObject.Find("LGT_Sun");
        if (sun != null)
        {
            var l = sun.GetComponent<Light>();
            if (l != null)
            {
                l.color = new Color(1.00f, 0.97f, 0.92f);
                l.intensity = 1.00f;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.70f;
            }
            // 从街道右上方斜照店铺立面（店铺立面朝 -z，光要有 +z 分量才能照到它）
            sun.transform.rotation = Quaternion.Euler(52f, 22f, 0f);
            Debug.Log("[CS423] 平行光校正: intensity 1.00 / rot(52,22,0)");
        }

        // ---------- 2) 环境光 + 天空盒 ----------
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 0.65f;

        var sky = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Skybox_Street.mat");
        if (sky != null)
        {
            sky.SetColor("_SkyTint", new Color(0.46f, 0.60f, 0.80f));
            sky.SetFloat("_AtmosphereThickness", 0.55f);
            sky.SetFloat("_Exposure", 0.85f);
            sky.SetColor("_GroundColor", new Color(0.40f, 0.41f, 0.44f));
            EditorUtility.SetDirty(sky);
        }
        Debug.Log("[CS423] 环境光 0.42 / 天空盒已调");

        // ---------- 3) 打印材质名并压亮度 ----------
        var root = GameObject.Find("Store_Street_Set");
        var names = new List<string>();
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m != null && !names.Contains(m.name)) names.Add(m.name);
        Debug.Log("[CS423] 街区材质名: " + string.Join(", ", names.ToArray()));

        // 统一压一档亮度（原来是 Blender 预览用的，进 Unity 后偏亮）
        var darker = new Dictionary<string, Color>
        {
            { "M_Block_Wall",   new Color(0.50f, 0.48f, 0.45f) },
            { "M_Facade_Frame", new Color(0.17f, 0.18f, 0.20f) },
            { "M_Street_Curb",  new Color(0.52f, 0.51f, 0.49f) },
            { "M_Street_Mark",  new Color(0.76f, 0.76f, 0.72f) },
            { "M_Block_Dark",   new Color(0.11f, 0.11f, 0.13f) },
        };
        foreach (var kv in darker)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + kv.Key + ".mat");
            if (mat == null) { Debug.LogWarning("[CS423] 缺材质 " + kv.Key); continue; }
            mat.SetColor("_BaseColor", kv.Value);
            EditorUtility.SetDirty(mat);
        }

        // 店招与品牌标记：emission 提亮，抵消整体压暗
        var sign = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Facade_Sign.mat");
        if (sign != null)
        {
            sign.EnableKeyword("_EMISSION");
            sign.SetColor("_BaseColor", new Color(0.86f, 0.89f, 0.92f));
            sign.SetColor("_EmissionColor", new Color(0.72f, 0.82f, 0.95f) * 2.4f);
            EditorUtility.SetDirty(sign);
        }
        var logo = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Facade_Logo.mat");
        if (logo != null)
        {
            logo.EnableKeyword("_EMISSION");
            logo.SetColor("_BaseColor", new Color(0.06f, 0.52f, 0.48f));
            logo.SetColor("_EmissionColor", new Color(0.10f, 0.85f, 0.78f) * 3.5f);
            EditorUtility.SetDirty(logo);
        }
        var awning = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Facade_Awning.mat");
        if (awning != null)
        {
            awning.SetColor("_BaseColor", new Color(0.28f, 0.09f, 0.11f));
            EditorUtility.SetDirty(awning);
        }
        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        // ---------- 4) 重拍 ----------
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
        Shoot("unity_street_01_街上回望店铺.png", new Vector3(1.2f, 1.58f, -9.6f), new Vector3(1.0f, 1.20f, -3.0f), 42f);
        Shoot("unity_street_02_斜看门面.png", new Vector3(8.5f, 1.66f, -5.2f), new Vector3(-0.6f, 1.35f, -3.0f), 44f);
        Shoot("unity_street_03_街区俯视.png", new Vector3(-2.0f, 17.0f, -1.5f), new Vector3(1.0f, 0.0f, -7.5f), 44f);

        Debug.Log("[CS423] 街区观感校正完成");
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
