// CS423 —— 收银台模型体检 + 重拍预览
// 打印新柜台的真实包围盒 / 位置 / 缩放，并用 Blender 里已验证的机位重拍
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CounterAudit
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_audit";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;
    static double deadline;

    static CounterAudit()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 600.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/体检并重拍收银台")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 体检失败: " + e); }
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
            Debug.LogError("[CS423] 体检出错: " + e);
        }
    }

    static void Run()
    {
        var root = GameObject.Find("Store_Counter_Set");
        if (root == null) { Debug.LogError("[CS423] 场景里没有 Store_Counter_Set"); return; }

        var b = new Bounds(root.transform.position, Vector3.zero);
        int n = 0;
        bool first = true;
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
            n++;
        }
        Debug.Log("[CS423] 体检 root pos=" + root.transform.position
                  + " scale=" + root.transform.localScale
                  + " 渲染体=" + n
                  + " 子物体=" + root.transform.childCount
                  + " bounds.center=" + b.center + " bounds.size=" + b.size);

        foreach (var nm in new[] { "SM_Counter_Body", "SM_Counter_Top", "SM_POS_Screen", "SM_Bin_Body", "SM_Gum_01_01" })
        {
            var t = FindDeep(root.transform, nm);
            Debug.Log("[CS423] 体检 " + nm + " -> " + (t == null ? "缺失" : t.position.ToString("F3")));
        }

        Debug.Log("[CS423] 体检 旧方块 SM_Counter=" + (GameObject.Find("SM_Counter") == null ? "已删除" : "仍在")
                  + " SM_Register=" + (GameObject.Find("SM_Register") == null ? "已删除" : "仍在")
                  + " Checkout_Interact=" + (GameObject.Find("Checkout_Interact") == null ? "缺失" : "存在"));

        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

        // 机位：Unity 里整个店铺是 X 镜像的，映射为 (-x, z, -y)
        Shoot("unity_counter_01_顾客近景.png",
              new Vector3(-1.58f, 1.46f, -0.50f), new Vector3(-2.74f, 0.96f, -1.55f), 42f);
        Shoot("unity_counter_02_店内中景.png",
              new Vector3(0.20f, 1.60f, -1.60f), new Vector3(-2.75f, 0.90f, -1.62f), 40f);
        Shoot("unity_counter_03_员工侧.png",
              new Vector3(-3.52f, 1.62f, -2.85f), new Vector3(-2.64f, 0.98f, -1.34f), 44f);
        Shoot("unity_counter_04_台面近景.png",
              new Vector3(-1.95f, 1.75f, -1.10f), new Vector3(-2.60f, 1.02f, -1.68f), 40f);

        Debug.Log("[CS423] 体检预览图已输出");
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            var r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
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
