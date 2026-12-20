// 一次性：暖色提亮（v10）
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeBuildV10
{
    const string Marker = "Assets/Store/.cafe_build_v10";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV10() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v10"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v10_error.txt"), e.ToString()); }
    }

    static void SetMat(string name, Color c, float smooth)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
        if (m == null) return;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
    }

    static void Run()
    {
        var sb = new StringBuilder();
        SetMat("M_Cafe_Wall", new Color(.82f, .795f, .745f, 1f), .16f);
        SetMat("M_Cafe_Ceiling", new Color(.76f, .755f, .735f, 1f), .10f);
        SetMat("M_Cafe_Floor", new Color(.24f, .175f, .125f, 1f), .38f);
        AssetDatabase.SaveAssets();

        var lp = GameObject.Find("CAFE_Lights");
        if (lp != null)
        {
            var arr = new (string, float, float)[] {
                ("LGT_Cafe_01", 2.4f, 3.4f), ("LGT_Cafe_02", 2.4f, 3.4f), ("LGT_Cafe_03", 2.8f, 3.6f),
                ("LGT_Cafe_Entry", 3.0f, 3.6f), ("LGT_Cafe_OrderSpot", 1.4f, 2.4f), ("LGT_Cafe_Sconce", 1.6f, 2.8f)
            };
            foreach (var it in arr)
            {
                var t = lp.transform.Find(it.Item1);
                if (t == null) continue;
                var l = t.GetComponent<Light>();
                if (l == null) continue;
                l.intensity = it.Item2; l.range = it.Item3;
                l.color = new Color(1f, .84f, .66f);
            }
            sb.AppendLine("灯光调暖提亮");
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_u10_01_街道正视", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f),
            ("cafe_u10_02_店内",     new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_u10_03_座位区",   new Vector3(-6.35f, 1.60f,  -2.30f), new Vector3(-8.20f, 0.85f,  1.20f), 62f),
            ("cafe_u10_04_街景整体", new Vector3(-1.20f, 2.60f, -8.40f), new Vector3(-6.40f, 1.30f, -2.80f), 55f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);
        File.WriteAllText(Path.Combine(Dir, "cafe_build_v10.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam10");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 300f;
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
