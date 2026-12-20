// 一次性：开关面板对位/对比度 + 最终成图（v16）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeBuildV16
{
    const string Marker = "Assets/Store/.cafe_build_v16";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV16() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v16"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v16_error.txt"), e.ToString()); Debug.LogError("[CAFE-V16] " + e); }
    }

    static Material EnsureMat(string name, Color c, float smooth)
    {
        var path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", .1f);
        m.DisableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var panel = GameObject.Find("CAFE_SwitchPanel");
        var root = GameObject.Find("CAFE_Root");
        var lp = GameObject.Find("CAFE_Lights");
        Light[] lights = lp != null ? lp.GetComponentsInChildren<Light>(true) : new Light[0];

        if (panel == null) { sb.AppendLine("[错误] 无 CAFE_SwitchPanel"); }
        else
        {
            var darkMat = EnsureMat("M_Cafe_SwitchPlate", new Color(.15f, .155f, .16f, 1f), .38f);
            AssetDatabase.SaveAssets();
            panel.transform.position = new Vector3(-6.28f, 1.10f, -3.092f);
            var plate = panel.transform.Find("CAFE_SwitchPlate");
            if (plate != null)
            {
                plate.localPosition = new Vector3(0f, 0f, 0.006f);
                var r = plate.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = darkMat;
            }
            var btn = panel.transform.Find("CAFE_SwitchBtn");
            if (btn != null)
            {
                btn.localPosition = new Vector3(0f, -0.048f, 0.018f);
                var r = btn.GetComponent<Renderer>();
                if (r != null && darkMat != null) r.sharedMaterial = darkMat;
            }
            sb.AppendLine("面板对位完成");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_final_u_01_街景正视", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f),
            ("cafe_final_u_02_门内开灯", new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_final_u_03_开关特写", new Vector3(-6.55f, 1.20f,  -2.05f), new Vector3(-6.28f, 1.08f, -3.09f), 42f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);

        if (root != null)
        {
            var savedL = lights.Select(l => l.enabled).ToArray();
            foreach (var l in lights) l.enabled = false;
            var glows = root.GetComponentsInChildren<Renderer>(true)
                .Where(x => x.name.Contains("LampShade") || x.name.Contains("SconceBody")
                         || x.name.Contains("RWallLamp") || x.name.Contains("Downlight")).ToArray();
            var savedE = glows.Select(r => r.material.GetColor("_EmissionColor")).ToArray();
            foreach (var r in glows) r.material.SetColor("_EmissionColor", Color.black);
            var sign = root.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name == "SM_Cafe_Sign");
            Color e = Color.black, b = Color.white;
            if (sign != null) { e = sign.material.GetColor("_EmissionColor"); b = sign.material.GetColor("_BaseColor"); sign.material.SetColor("_EmissionColor", Color.black); sign.material.SetColor("_BaseColor", b * .35f); }

            Shot(sb, "cafe_final_u_04_门内关灯", new Vector3(-7.05f, 1.60f, -2.55f), new Vector3(-7.05f, 1.30f, 2.60f), 62f);
            Shot(sb, "cafe_final_u_05_关灯门面", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f);

            for (int i = 0; i < lights.Length; i++) lights[i].enabled = savedL[i];
            for (int i = 0; i < glows.Length; i++) glows[i].material.SetColor("_EmissionColor", savedE[i]);
            if (sign != null) { sign.material.SetColor("_EmissionColor", e); sign.material.SetColor("_BaseColor", b); }
        }

        File.WriteAllText(Path.Combine(Dir, "cafe_build_v16.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam16");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 300f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.renderType = CameraRenderType.Base;
        int W = 1100, H = 720;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        sb.AppendLine("shot " + name);
    }
}
