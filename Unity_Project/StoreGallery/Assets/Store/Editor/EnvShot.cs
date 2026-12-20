// CS423 便利店 —— 环境交互验收图（门开/关、灯开/关）v2
// 不依赖 Play 模式：临时改状态 -> 渲染 -> 还原，不保存场景
// 首次保存脚本后自动跑一次；也可用菜单 Tools/CS423/渲染环境交互预览 重跑
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EnvShot
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_envshot";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;

    static double deadline;

    static EnvShot()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/渲染环境交互预览")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); }
        catch (System.Exception e) { Debug.LogError("[CS423] 环境预览失败: " + e); }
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
            Debug.LogError("[CS423] 环境预览出错: " + e);
        }
    }

    static void Run()
    {
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

        var root = GameObject.Find("Store_EnvProps_Set");
        if (root == null) { Debug.LogError("[CS423] 找不到 Store_EnvProps_Set"); return; }

        var doorA = FindDeep(root, "SM_FrontDoor_Swing_A");
        var doorB = FindDeep(root, "SM_FrontDoor_Swing_B");
        var fOut = FindDeep(root, "SM_FridgeDoor_Outer");
        var fIn = FindDeep(root, "SM_FridgeDoor_Inner");

        Vector3 camDoor = new Vector3(-1.30f, 1.56f, 0.15f);
        Vector3 tgtDoor = new Vector3(1.20f, 1.20f, -3.10f);

        // 1) 门关 + 灯开
        Shoot("unity_env_01_门关_灯开.png", camDoor, tgtDoor, 46f);

        // 2) 门开（两扇同时）
        var rotA = doorA != null ? doorA.localRotation : Quaternion.identity;
        var rotB = doorB != null ? doorB.localRotation : Quaternion.identity;
        if (doorA != null) doorA.localRotation = rotA * Quaternion.Euler(0f, 90f, 0f);
        if (doorB != null) doorB.localRotation = rotB * Quaternion.Euler(0f, -90f, 0f);
        Shoot("unity_env_02_门开_灯开.png", camDoor, tgtDoor, 46f);

        // 3) 门开 + 灯关（自发光 + 环境光一起压）
        var emissives = CollectEmissive();
        var saved = new Color[emissives.Count];
        for (int i = 0; i < emissives.Count; i++)
        {
            saved[i] = emissives[i].sharedMaterial.GetColor("_EmissionColor");
            emissives[i].sharedMaterial.SetColor("_EmissionColor", Color.black);
        }
        float baseAmb = RenderSettings.ambientIntensity;
        RenderSettings.ambientIntensity = baseAmb * 0.22f;
        var lights = CollectPanelLights();
        bool[] wasOn = new bool[lights.Count];
        for (int i = 0; i < lights.Count; i++) { wasOn[i] = lights[i].enabled; lights[i].enabled = false; }

        Shoot("unity_env_03_门开_灯关.png", camDoor, tgtDoor, 46f);

        // 还原灯光
        for (int i = 0; i < lights.Count; i++) lights[i].enabled = wasOn[i];
        RenderSettings.ambientIntensity = baseAmb;
        for (int i = 0; i < emissives.Count; i++)
            emissives[i].sharedMaterial.SetColor("_EmissionColor", saved[i]);

        // 4) 开关面板近景（13 × 16.5 cm 面板 + 8.5 × 10.2 cm 按钮）
        Shoot("unity_env_04_开关面板.png",
              new Vector3(1.50f, 1.35f, -2.15f),
              new Vector3(2.25f, 1.15f, -2.99f), 40f);

        // 5) 冷柜推拉门：关 / 开（同机位对比）
        var posOut = fOut != null ? fOut.localPosition : Vector3.zero;
        var posIn = fIn != null ? fIn.localPosition : Vector3.zero;
        Vector3 camF = new Vector3(0.90f, 1.30f, 0.60f);
        Vector3 tgtF = new Vector3(0.90f, 1.05f, 2.32f);
        Shoot("unity_env_05_冷柜门关.png", camF, tgtF, 60f);
        // 点左扇：外层往 +x 滑 1.47，压到内层上，左半边敞开
        if (fOut != null) fOut.localPosition = posOut + new Vector3(1.47f, 0f, 0f);
        Shoot("unity_env_06_冷柜左门开.png", camF, tgtF, 60f);
        if (fOut != null) fOut.localPosition = posOut;
        // 点右扇：内层往 -x 滑 1.47，压到外层上，右半边敞开
        if (fIn != null) fIn.localPosition = posIn + new Vector3(-1.47f, 0f, 0f);
        Shoot("unity_env_07_冷柜右门开.png", camF, tgtF, 60f);

        // 全部还原（不保存场景，避免把临时状态写进去）
        if (doorA != null) doorA.localRotation = rotA;
        if (doorB != null) doorB.localRotation = rotB;
        if (fOut != null) fOut.localPosition = posOut;
        if (fIn != null) fIn.localPosition = posIn;

        Debug.Log("[CS423] 环境交互预览已输出到 " + OutDir);
    }

    static Transform FindDeep(GameObject root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static System.Collections.Generic.List<Renderer> CollectEmissive()
    {
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.name.StartsWith("SM_LightPanel")) list.Add(r);
        }
        return list;
    }

    static System.Collections.Generic.List<Light> CollectPanelLights()
    {
        var list = new System.Collections.Generic.List<Light>();
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.name.Contains("Light_Panel")) list.Add(l);
        return list;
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
