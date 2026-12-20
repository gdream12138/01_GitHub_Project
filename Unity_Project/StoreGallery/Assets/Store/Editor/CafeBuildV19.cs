// 一次性：外墙色调再取中和值，出对照图（v19）
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeBuildV19
{
    const string Marker = "Assets/Store/.cafe_build_v19";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV19() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v19"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v19_error.txt"), e.ToString()); Debug.LogError("[CAFE-V19] " + e); }
    }

    static void SetC(string n, Color c, float sm)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
        if (m == null) return;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", sm);
        EditorUtility.SetDirty(m);
    }

    static void Run()
    {
        var sb = new StringBuilder();
        SetC("M_Cafe_Facade", new Color(.585f, .560f, .515f, 1f), .21f);
        SetC("M_Cafe_Cornice", new Color(.665f, .645f, .605f, 1f), .20f);
        SetC("M_Cafe_BaseStone", new Color(.30f, .285f, .260f, 1f), .28f);
        AssetDatabase.SaveAssets();
        sb.AppendLine("外墙 0.585/0.560/0.515");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_final_u_11_街道两店", new Vector3(-4.20f, 2.10f, -14.00f), new Vector3(-3.60f, 1.60f, -3.20f), 42f),
            ("cafe_final_u_12_门面正看", new Vector3(-7.05f, 1.75f, -9.40f), new Vector3(-7.05f, 1.48f, -3.15f), 46f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);
        File.WriteAllText(Path.Combine(Dir, "cafe_build_v19.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam19");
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
