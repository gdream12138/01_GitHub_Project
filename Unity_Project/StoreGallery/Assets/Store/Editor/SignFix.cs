// 修复招牌材质：清掉场景里的黑色实例材质，重新指向资产材质并调好亮度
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
public static class SignFix
{
    const string Marker = "Assets/Store/.sign_fix_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Report = @"D:\CS423期末项目资源\06_Preview\sign_fix.txt";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";

    static SignFix() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { File.WriteAllText(Report, "FAILED\n" + e); Debug.LogError("[SIGN-FIX] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();

        var box = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Facade_SignBox.mat");
        var logo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Facade_Logo_Emissive.mat");

        // 灯箱：不要超过 1，否则没有色调管理时直接过曝纯白
        box.SetColor("_BaseColor", new Color(0.90f, 0.94f, 1.00f, 1f));
        box.SetColor("_EmissionColor", new Color(0.58f, 0.66f, 0.76f, 1f));
        box.EnableKeyword("_EMISSION");
        // 绿色标记：提亮到能压过灯箱
        logo.SetColor("_BaseColor", new Color(0.05f, 0.42f, 0.38f, 1f));
        logo.SetColor("_EmissionColor", new Color(0.09f, 0.72f, 0.64f, 1f));
        logo.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(box); EditorUtility.SetDirty(logo);
        AssetDatabase.SaveAssets();
        sb.AppendLine("资产材质: 灯箱 emission=(0.58,0.66,0.76) 标记 emission=(0.09,0.72,0.64)");

        var map = new (string name, Material mat)[]
        {
            ("SM_Facade_Sign", box),
            ("SM_Facade_LogoBar_01", logo),
            ("SM_Facade_LogoBar_02", logo),
            ("SM_Facade_LogoMark", logo),
        };
        var signRenderers = new System.Collections.Generic.List<Renderer>();
        foreach (var (name, mat) in map)
        {
            var go = GameObject.Find(name);
            if (go == null) { sb.AppendLine("缺少 " + name); continue; }
            var r = go.GetComponent<Renderer>();
            sb.AppendLine($"  {name}: 原材质={r.sharedMaterial.name} -> {mat.name}");
            r.sharedMaterial = mat;              // 用 sharedMaterial，清掉运行时实例
            EditorUtility.SetDirty(r);
            signRenderers.Add(r);
        }

        var ls = Object.FindObjectsByType<LightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (ls != null)
        {
            ls.signs = signRenderers.ToArray();
            ls.signEmissionPower = 1f;
            EditorUtility.SetDirty(ls);
            sb.AppendLine($"灯开关 signs={ls.signs.Length}, signEmissionPower={ls.signEmissionPower}");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        sb.AppendLine("场景已保存");

        var b = signRenderers[0].bounds;
        Shot(sb, "sign_fix_01_特写", b.center + new Vector3(0f, 0f, -3.4f), b.center, 42f);
        Shot(sb, "sign_fix_02_正面", b.center + new Vector3(0f, -0.35f, -8.6f), b.center, 40f);

        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[SIGN-FIX]\n" + sb);
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__SignFixCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 300f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderType = CameraRenderType.Base;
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
        File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        sb.AppendLine("shot " + name);
    }
}
