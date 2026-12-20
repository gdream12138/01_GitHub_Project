// CS423 —— 收银台接入收尾
// 1) 结账交互点位置纠偏（场景是 X 镜像的，+x 要翻到 -x）
// 2) 材质按 URP 观感微调（无 AgX 压缩，台面/木条偏黑、口香糖过饱和）
// 3) 重拍两张验证图
// 菜单 Tools/CS423/收银台收尾
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CounterFix
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_fix";
    const string MatDir = "Assets/Store/Materials";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;
    static double deadline;

    static CounterFix()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/收银台收尾")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 收银台收尾失败: " + e); }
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
            Debug.LogError("[CS423] 收银台收尾出错: " + e);
        }
    }

    static void Run()
    {
        var scene = SceneManager.GetActiveScene();

        // 1) 交互点纠偏
        var hit = GameObject.Find("Checkout_Interact");
        if (hit != null)
        {
            var p = hit.transform.position;
            if (p.x > 0f)
            {
                hit.transform.position = new Vector3(-p.x, p.y, p.z);
                Debug.Log("[CS423] 结账交互点纠偏 -> " + hit.transform.position);
            }
            Debug.Log("[CS423] 结账交互点位置 = " + hit.transform.position);
        }
        else
        {
            Debug.LogWarning("[CS423] 场景里没有 Checkout_Interact");
        }

        // 2) 材质按 URP 观感微调
        Set("M_Counter_Top",    new Color(0.100f, 0.110f, 0.135f), 0.05f, 0.66f, Color.black, 0f);
        Set("M_Counter_Wood",   new Color(0.400f, 0.220f, 0.120f), 0f, 0.55f, Color.black, 0f);
        Set("M_Counter_Shadow", new Color(0.090f, 0.090f, 0.110f), 0f, 0.42f, Color.black, 0f);
        Set("M_Bin_Lid",        new Color(0.620f, 0.640f, 0.670f), 0.35f, 0.65f, Color.black, 0f);

        Set("M_Gum_01", new Color(0.78f, 0.46f, 0.49f), 0f, 0.62f, Color.black, 0f);
        Set("M_Gum_02", new Color(0.46f, 0.62f, 0.78f), 0f, 0.62f, Color.black, 0f);
        Set("M_Gum_03", new Color(0.90f, 0.78f, 0.46f), 0f, 0.62f, Color.black, 0f);
        Set("M_Gum_04", new Color(0.48f, 0.68f, 0.57f), 0f, 0.62f, Color.black, 0f);
        Set("M_Gum_05", new Color(0.86f, 0.58f, 0.46f), 0f, 0.62f, Color.black, 0f);
        Set("M_Gum_06", new Color(0.70f, 0.52f, 0.74f), 0f, 0.62f, Color.black, 0f);
        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        // 3) 重拍
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);
        Shoot("unity_counter_01_顾客近景.png",
              new Vector3(-1.58f, 1.46f, -0.50f), new Vector3(-2.74f, 0.96f, -1.55f), 42f);
        Shoot("unity_counter_02_店内中景.png",
              new Vector3(0.20f, 1.60f, -1.60f), new Vector3(-2.75f, 0.90f, -1.62f), 40f);
        Shoot("unity_counter_04_台面近景.png",
              new Vector3(-1.95f, 1.75f, -1.10f), new Vector3(-2.60f, 1.02f, -1.68f), 40f);

        Debug.Log("[CS423] 收银台收尾完成");
    }

    static void Set(string name, Color c, float metallic, float smoothness, Color emission, float power)
    {
        string path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Debug.LogWarning("[CS423] 缺少材质 " + path);
            return;
        }
        mat.SetColor("_BaseColor", c);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (power > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(emission.r * power, emission.g * power, emission.b * power, 1f));
        }
        EditorUtility.SetDirty(mat);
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
