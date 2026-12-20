// 诊断：招牌上的绿色标记在 Unity 里的位置/材质/可见性，并出一张招牌特写
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class SignLogoDiag
{
    const string Marker = "Assets/Store/.sign_logo_diag_v1";
    const string Report = @"D:\CS423期末项目资源\06_Preview\sign_logo_diag.txt";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";

    static SignLogoDiag() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { File.WriteAllText(Report, "FAILED\n" + e); Debug.LogError("[LOGO-DIAG] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var names = new[] { "SM_Facade_Sign", "SM_Facade_LogoBar_01", "SM_Facade_LogoBar_02", "SM_Facade_LogoMark", "SM_Facade_SignText" };
        foreach (var n in names)
        {
            var go = GameObject.Find(n);
            if (go == null) { sb.AppendLine(n + ": 不存在"); continue; }
            var r = go.GetComponent<Renderer>();
            if (r == null) { sb.AppendLine(n + ": 无 renderer"); continue; }
            var m = r.sharedMaterial;
            var bb = r.bounds;
            sb.AppendLine($"{n}: enabled={r.enabled} bounds center={bb.center:F3} size={bb.size:F3}");
            sb.AppendLine($"    材质={(m ? m.name : "null")} shader={(m && m.shader ? m.shader.name : "null")}");
            if (m != null)
            {
                sb.AppendLine($"    _BaseColor={m.GetColor("_BaseColor"):F2} _EmissionColor={(m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString("F2") : "n/a")} kw_EMISSION={m.IsKeywordEnabled("_EMISSION")}");
            }
            sb.AppendLine($"    子网格数={go.GetComponentsInChildren<MeshRenderer>().Length} mesh={(go.GetComponent<MeshFilter>() ? go.GetComponent<MeshFilter>().sharedMesh.name : "null")}");
        }

        var signR = GameObject.Find("SM_Facade_Sign").GetComponent<Renderer>();
        Bounds b = signR.bounds;
        Shot(sb, "sign_logo_diag_01_特写", b.center + new Vector3(0f, 0f, -3.2f), b.center, 42f);
        Shot(sb, "sign_logo_diag_02_特写远", b.center + new Vector3(0f, -0.1f, -6.0f), b.center, 30f);

        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[LOGO-DIAG]\n" + sb);
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__LogoDiagCam");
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
