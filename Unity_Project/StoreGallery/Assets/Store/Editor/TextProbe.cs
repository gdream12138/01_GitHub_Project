// 一次性：四种组合对照（TextMesh/Canvas × 0°/180°），定位朝向与镜像
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

[InitializeOnLoad]
public static class TextProbe
{
    const string Marker = "Assets/Store/.text_probe_v6";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    static System.Text.StringBuilder sb = new System.Text.StringBuilder();

    static TextProbe() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        try { Run(); File.WriteAllText(Marker, "6"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "text_probe_err.txt"), e.ToString() + "\n---\n" + sb); }
        File.WriteAllText(Path.Combine(Dir, "text_probe.txt"), sb.ToString());
    }

    static void Run()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Gallery/Fonts/SimHei.ttf");
        sb.AppendLine("font=" + (font != null));
        var made = new System.Collections.Generic.List<GameObject>();

        Try("A_TM_0", () => made.Add(TM(font, new Vector3(-7.05f, 1.60f, 2.40f), 0f, Color.white, "A 拿铁 22")));
        Try("B_TM_180", () => made.Add(TM(font, new Vector3(-7.05f, 1.48f, 2.40f), 180f, Color.yellow, "B 拿铁 22")));
        Try("C_CV_0", () => made.Add(CV(font, new Vector3(-7.05f, 1.30f, 2.40f), 0f, Color.cyan)));
        Try("D_CV_180", () => made.Add(CV(font, new Vector3(-7.05f, 1.10f, 2.40f), 180f, Color.magenta)));

        Shot("text_probe_05", new Vector3(-7.05f, 1.35f, 0.90f), new Vector3(-7.05f, 1.35f, 2.40f), 36f);
        foreach (var g in made) { if (g != null) Object.DestroyImmediate(g); }
    }

    static void Try(string label, System.Action act)
    {
        try { act(); sb.AppendLine(label + " ok"); }
        catch (System.Exception e) { sb.AppendLine(label + " FAIL " + e.GetType().Name + " " + e.Message); }
    }

    static GameObject TM(Font font, Vector3 pos, float yaw, Color c, string text)
    {
        var go = new GameObject("P_TM_" + yaw);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        var tm = go.AddComponent<TextMesh>();
        tm.font = font;
        tm.fontSize = 100;
        tm.characterSize = 0.0025f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = c;
        tm.text = text;
        if (font.material != null) mr.sharedMaterial = font.material;
        sb.AppendLine("  tm bounds=" + mr.bounds.size);
        return go;
    }

    static GameObject CV(Font font, Vector3 pos, float yaw, Color c)
    {
        var go = new GameObject("P_CV_" + yaw);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * 0.0005f;
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(600f, 150f);

        var bg = new GameObject("BG");
        bg.transform.SetParent(go.transform, false);
        var brt = bg.AddComponent<RectTransform>();
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
        var img = bg.AddComponent<Image>(); img.color = new Color(.08f, .20f, .16f, 1f); img.raycastTarget = false;

        var t = new GameObject("T");
        t.transform.SetParent(go.transform, false);
        var trt = t.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        var txt = t.AddComponent<Text>();
        txt.font = font; txt.fontSize = 40; txt.color = c; txt.alignment = TextAnchor.MiddleCenter;
        txt.text = (yaw > 90f ? "D 拿铁 22" : "C 拿铁 22");
        return go;
    }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__ProbeCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 300f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.renderType = CameraRenderType.Base;

        int W = 1100, H = 720;
        var rt2 = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt2;
        cam.Render();
        RenderTexture.active = rt2;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt2.Release(); Object.DestroyImmediate(rt2);
    }
}
