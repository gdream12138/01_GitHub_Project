// 一次性：取杯点周边取景 + 杯子真实位置
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeLook
{
    const string Marker = "Assets/Store/.cafe_look_v1";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";

    static CafeLook() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (SceneManager.GetActiveScene().path != "Assets/Store/Scenes/Store.unity") return;
        try { Run(); File.WriteAllText(Marker, "1"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_look_err.txt"), e.ToString()); }
    }

    static void Run()
    {
        var sys = GameObject.Find("CAFE_Root").GetComponent<CafeOrderSystem>();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("cup=" + (sys.cup != null));
        if (sys.cup != null)
        {
            sys.cup.SetActive(true);
            sb.AppendLine("cup pos=" + sys.cup.transform.position);
            foreach (var r in sys.cup.GetComponentsInChildren<Renderer>())
                sb.AppendLine("  " + r.name + " " + r.bounds.min + " .. " + r.bounds.max);
        }

        Shot("look_01_前柜台全景", new Vector3(-7.00f, 1.55f, 1.05f), new Vector3(-7.00f, 1.10f, 2.70f), 62f);
        Shot("look_02_取杯位近景", new Vector3(-7.55f, 1.30f, 2.00f), new Vector3(-7.75f, 1.10f, 2.54f), 48f);
        Shot("look_03_取杯位俯视", new Vector3(-7.75f, 1.65f, 2.20f), new Vector3(-7.75f, 1.06f, 2.54f), 55f);

        sys.cup.SetActive(false);
        File.WriteAllText(Path.Combine(Dir, "cafe_look.txt"), sb.ToString());
    }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__LookCam");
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
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release(); Object.DestroyImmediate(rt);
    }
}
