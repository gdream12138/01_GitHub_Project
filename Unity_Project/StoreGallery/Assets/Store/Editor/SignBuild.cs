// CS423 便利店 —— 招牌接入：引字 FBX、建发光材质、接灯开关
// 一次性脚本（marker 控制），菜单 Tools/CS423/招牌接入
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
public static class SignBuild
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.sign_build_v1";
    const string FbxPath = "Assets/Store/Models/Sign/SM_Facade_SignText.fbx";
    const string MatDir = "Assets/Store/Materials";
    const string Report = @"D:\CS423期末项目资源\06_Preview\sign_unity.txt";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";

    static SignBuild() { EditorApplication.delayCall += TryRun; }

    [MenuItem("Tools/CS423/招牌接入")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); } catch (System.Exception e) { Debug.LogError("[SIGN] 失败: " + e); }
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("[SIGN] 非 Store 场景"); return; }
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { File.WriteAllText(Report, "FAILED\n" + e); Debug.LogError("[SIGN] 失败: " + e); }
    }

    static Material MakeMat(string name, Color baseColor, float smooth, Color? emission)
    {
        string path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Smoothness", smooth);
        mat.SetFloat("_Metallic", 0f);
        if (emission.HasValue && emission.Value.maxColorComponent > 0.001f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();

        AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        // 材质：基值 = 目标发光 / LightSwitch 的 emissionPower(2.2)
        var matBox = MakeMat("M_Facade_SignBox", new Color(0.90f, 0.94f, 1.00f), 0.30f,
                             new Color(0.52f, 0.61f, 0.70f));
        var matLogo = MakeMat("M_Facade_Logo_Emissive", new Color(0.020f, 0.300f, 0.280f), 0.35f,
                              new Color(0.023f, 0.250f, 0.225f));
        var matText = MakeMat("M_Facade_SignText", new Color(0.020f, 0.290f, 0.270f), 0.45f, null);
        sb.AppendLine("材质: " + matBox.name + " / " + matLogo.name + " / " + matText.name);

        // 灯箱 + 绿色标记换材质
        var targets = new[] { "SM_Facade_Sign", "SM_Facade_LogoBar_01", "SM_Facade_LogoBar_02", "SM_Facade_LogoMark" };
        var signRenderers = new System.Collections.Generic.List<Renderer>();
        foreach (var tn in targets)
        {
            var go = GameObject.Find(tn);
            if (go == null) { sb.AppendLine("缺少对象: " + tn); continue; }
            var r = go.GetComponent<Renderer>();
            if (r == null) { sb.AppendLine("无 Renderer: " + tn); continue; }
            r.sharedMaterial = tn.Contains("Sign") && !tn.Contains("Logo") ? matBox : matLogo;
            signRenderers.Add(r);
            sb.AppendLine($"  {tn}: 材质 -> {r.sharedMaterial.name}，enabled={r.enabled}");
        }
        var signRenderer = signRenderers.FirstOrDefault(r => r.name == "SM_Facade_Sign");
        if (signRenderer != null)
        {
            var b = signRenderer.bounds;
            sb.AppendLine($"招牌世界 bounds center={b.center:F3} size={b.size:F3}");
        }

        // 文字：实例化 FBX 到场景根
        var existing = GameObject.Find("SM_Facade_SignText");
        if (existing != null) sb.AppendLine("已存在文字对象，复用");
        else
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (prefab == null) { sb.AppendLine("FBX 导入失败"); }
            else
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = "SM_Facade_SignText";
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                var rs = inst.GetComponentsInChildren<Renderer>(true);
                foreach (var r in rs) r.sharedMaterial = matText;
                var wb = rs.Length > 0 ? rs[0].bounds : new Bounds();
                sb.AppendLine($"文字已实例化：renderer {rs.Length} 个，bounds center={wb.center:F3} size={wb.size:F3}");
            }
        }

        // 接灯开关
        var ls = Object.FindObjectsByType<LightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (ls == null) sb.AppendLine("没有 LightSwitch");
        else
        {
            ls.signs = signRenderers.ToArray();
            EditorUtility.SetDirty(ls);
            sb.AppendLine("灯开关 signs 写入 " + ls.signs.Length + " 个：" + string.Join(", ", ls.signs.Select(x => x.name)));
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        sb.AppendLine("场景已保存");

        ShootStates(sb, signRenderer);
        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[SIGN] 完成\n" + sb);
    }

    // 渲染开灯 / 关灯两态（临时改值，跑完恢复）
    static void ShootStates(StringBuilder sb, Renderer sign)
    {
        Bounds b = sign != null ? sign.bounds : new Bounds(new Vector3(0, 2.5f, -3.15f), new Vector3(3, 1, 1));
        Vector3 target = b.center;
        Vector3 far = target + new Vector3(-0.2f, -0.35f, -9.5f);

        var ls = Object.FindObjectsByType<LightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                           .Where(l => l.name.Contains("Panel")).ToArray();
        float amb = RenderSettings.ambientIntensity;
        var emissives = ls != null ? ls.signs : null;

        Shot(sb, "sign_unity_01_开灯", far, target, 42f);
        Shot(sb, "sign_unity_02_店铺正面", target + new Vector3(-0.9f, -0.45f, -12.5f), target + new Vector3(0, -0.45f, 0), 38f);

        // 关灯态
        foreach (var l in lights) l.enabled = false;
        RenderSettings.ambientIntensity = amb * 0.22f;
        if (emissives != null)
            foreach (var r in emissives)
                if (r != null) r.material.SetColor("_EmissionColor", Color.black);
        DynamicGI.UpdateEnvironment();
        Shot(sb, "sign_unity_03_关灯", far, target, 42f);

        // 恢复
        foreach (var l in lights) l.enabled = true;
        RenderSettings.ambientIntensity = amb;
        if (emissives != null)
            foreach (var r in emissives)
                if (r != null && r.sharedMaterial != null)
                    r.material.SetColor("_EmissionColor",
                        r.sharedMaterial.GetColor("_EmissionColor") * 2.2f);
        DynamicGI.UpdateEnvironment();
        sb.AppendLine("两态渲染完成，已恢复开灯");
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__SignCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.03f;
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
