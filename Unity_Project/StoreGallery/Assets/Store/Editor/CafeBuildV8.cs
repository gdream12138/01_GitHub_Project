// 一次性：曝光/材质微调 + 店内碰撞（地面与四壁）+ 出图（v8）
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
public static class CafeBuildV8
{
    const string Marker = "Assets/Store/.cafe_build_v8";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV8() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v8"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v8_error.txt"), e.ToString()); Debug.LogError("[CAFE-V8] " + e); }
    }

    static void SetMat(string name, Color baseCol, float smooth, float met, float emMul = 0f, Color emis = default)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
        if (m == null) return;
        var c = baseCol; c.a = 1f;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", met);
        if (emMul > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emis * emMul); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        EditorUtility.SetDirty(m);
    }

    static void Run()
    {
        var sb = new StringBuilder();
        Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        SetMat("M_Cafe_Cabinet", C(.20f, .225f, .215f), .40f, 0f);
        SetMat("M_Cafe_Wood", C(.24f, .165f, .105f), .42f, 0f);
        SetMat("M_Cafe_Metal", C(.42f, .43f, .45f), .35f, .15f);
        SetMat("M_Cafe_Frame", C(.18f, .185f, .19f), .50f, .10f);
        SetMat("M_Cafe_Menu", C(.075f, .115f, .10f), .35f, 0f);
        SetMat("M_Cafe_Sign", C(.80f, .84f, .88f), .45f, 0f, 2.2f, C(.72f, .78f, .84f));
        AssetDatabase.SaveAssets();
        sb.AppendLine("材质已调整");

        var lp = GameObject.Find("CAFE_Lights");
        if (lp != null)
        {
            var arr = new (string, float, float)[] {
                ("LGT_Cafe_01", 2.6f, 3.8f), ("LGT_Cafe_02", 2.6f, 3.8f), ("LGT_Cafe_03", 2.8f, 3.8f),
                ("LGT_Cafe_Entry", 2.2f, 3.4f), ("LGT_Cafe_OrderSpot", 1.2f, 2.2f), ("LGT_Cafe_Sconce", 1.4f, 2.6f)
            };
            foreach (var it in arr)
            {
                var t = lp.transform.Find(it.Item1);
                if (t == null) continue;
                var l = t.GetComponent<Light>();
                if (l == null) continue;
                l.intensity = it.Item2; l.range = it.Item3;
            }
            sb.AppendLine("灯光已下调");
        }

        // 碰撞：地面 + 四壁（仅当缺失时创建）
        var col = GameObject.Find("CAFE_Colliders");
        if (col == null)
        {
            col = new GameObject("CAFE_Colliders");
            var floor = col.AddComponent<BoxCollider>();
            floor.center = new Vector3(-7.10f, -0.05f, 0.675f);
            floor.size = new Vector3(3.86f, 0.10f, 7.60f);

            void Box(string n, Vector3 center, Vector3 size)
            {
                var g = new GameObject(n);
                g.transform.SetParent(col.transform, false);
                var b = g.AddComponent<BoxCollider>();
                b.center = center; b.size = size;
            }
            Box("CAFE_Col_WallL", new Vector3(-5.175f, 1.5f, 0.675f), new Vector3(0.10f, 3.0f, 7.60f));
            Box("CAFE_Col_WallR", new Vector3(-9.025f, 1.5f, 0.675f), new Vector3(0.10f, 3.0f, 7.60f));
            Box("CAFE_Col_WallBack", new Vector3(-7.10f, 1.5f, 4.525f), new Vector3(3.86f, 3.0f, 0.10f));
            sb.AppendLine("新建 CAFE_Colliders（地面 + 三面墙）");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_u8_01_街道正视", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f),
            ("cafe_u8_02_店内纵深", new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_u8_03_吧台近景", new Vector3(-7.00f, 1.55f,   1.05f), new Vector3(-6.95f, 1.05f,  3.70f), 60f),
            ("cafe_u8_04_座位区",   new Vector3(-6.35f, 1.60f,  -2.30f), new Vector3(-8.20f, 0.85f,  1.20f), 62f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);
        File.WriteAllText(Path.Combine(Dir, "cafe_build_v8.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam8");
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
