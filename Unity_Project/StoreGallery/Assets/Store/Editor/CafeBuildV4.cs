// 一次性：统一外墙材质、调材质/灯光参数、重截图（v4）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeBuildV4
{
    const string Marker = "Assets/Store/.cafe_build_v4";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV4() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;

        var sb = new StringBuilder();

        // 街道基准墙材质
        Material baseWall = null;
        var refWall = GameObject.Find("Store_Street_Set/SM_Block_SelfWall_L");
        if (refWall != null)
        {
            var rr = refWall.GetComponent<Renderer>();
            if (rr != null) baseWall = rr.sharedMaterial;
        }
        sb.AppendLine("街道基准墙材质 = " + (baseWall != null ? baseWall.name + " shader=" + baseWall.shader.name : "null"));
        if (baseWall != null)
        {
            sb.AppendLine($"  baseColor={baseWall.GetColor("_BaseColor")} smooth={baseWall.GetFloat("_Smoothness")} met={baseWall.GetFloat("_Metallic")}");
        }

        // 咖啡店外墙 / 补缝墙统一到基准材质
        if (baseWall != null)
        {
            int cnt = 0;
            var root0 = GameObject.Find("CAFE_Root");
            foreach (var r in root0.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("SM_SelfWall_Cafe")))
            { r.sharedMaterial = baseWall; cnt++; }
            var seam = GameObject.Find("Store_Street_Set/SM_Block_SeamWall_Cafe");
            if (seam != null) { seam.GetComponent<Renderer>().sharedMaterial = baseWall; cnt++; }
            sb.AppendLine("外墙统一: " + cnt + " 个");
        }

        // 材质参数微调
        void SetMat(string name, Color baseCol, float smooth, float met, Color emis, float emMul, bool transparent, float alpha)
        {
            var p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { sb.AppendLine("  [缺] " + name); return; }
            var c = baseCol; c.a = alpha;
            if (transparent) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent"); }
            else { m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f); m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque"); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", met);
            if (emMul > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emis * emMul); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            EditorUtility.SetDirty(m);
        }
        Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        SetMat("M_Cafe_Sign", C(.80f, .84f, .88f), .45f, 0f, C(.72f, .78f, .84f), 1.05f, false, 1f);
        SetMat("M_Cafe_Logo", C(.055f, .33f, .28f), .35f, 0f, Color.black, 0f, false, 1f);
        SetMat("M_Cafe_Lamp", C(.90f, .88f, .84f), .5f, 0f, C(1f, .95f, .88f), 1.6f, false, 1f);
        SetMat("M_Cafe_ScreenUI", C(.62f, .80f, .78f), .4f, 0f, C(.62f, .80f, .78f), .9f, false, 1f);
        SetMat("M_Cafe_Metal", C(.30f, .31f, .33f), .45f, .25f, Color.black, 0f, false, 1f);
        SetMat("M_Cafe_Frame", C(.14f, .145f, .15f), .50f, .15f, Color.black, 0f, false, 1f);
        SetMat("M_Cafe_Glass", C(.78f, .84f, .86f), .92f, 0f, Color.black, 0f, true, .10f);
        SetMat("M_Cafe_WinGlass", C(.78f, .84f, .86f), .92f, 0f, Color.black, 0f, true, .12f);
        SetMat("M_Cafe_CaseGlass", C(.82f, .88f, .88f), .92f, 0f, Color.black, 0f, true, .14f);
        SetMat("M_Cafe_Hopper", C(.80f, .78f, .74f), .55f, 0f, Color.black, 0f, true, .55f);
        SetMat("M_Cafe_Menu", C(.055f, .095f, .085f), .35f, 0f, Color.black, 0f, false, 1f);
        SetMat("M_Cafe_MenuLine", C(.80f, .82f, .79f), .35f, 0f, Color.black, 0f, false, 1f);
        AssetDatabase.SaveAssets();
        sb.AppendLine("材质参数已更新");

        // 灯光下调
        var lp = GameObject.Find("CAFE_Lights");
        if (lp != null)
        {
            var inten = new (string, float, float)[] {
                ("LGT_Cafe_01", 3.4f, 4.2f), ("LGT_Cafe_02", 3.4f, 4.2f), ("LGT_Cafe_03", 3.8f, 4.2f),
                ("LGT_Cafe_Entry", 2.6f, 3.6f), ("LGT_Cafe_OrderSpot", 1.4f, 2.6f), ("LGT_Cafe_Sconce", 1.6f, 2.8f)
            };
            foreach (var it in inten)
            {
                var t = lp.transform.Find(it.Item1);
                if (t == null) continue;
                var l = t.GetComponent<Light>();
                if (l == null) continue;
                l.intensity = it.Item2; l.range = it.Item3; l.shadowStrength = 0.35f;
            }
            sb.AppendLine("灯光已下调");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_u4_01_街道正视", new Vector3(-7.05f, 1.80f, -13.00f), new Vector3(-7.05f, 1.55f, -3.15f), 42f),
            ("cafe_u4_02_门口",     new Vector3(-7.05f, 1.60f,  -5.20f), new Vector3(-7.05f, 1.50f, -3.15f), 55f),
            ("cafe_u4_03_店内",     new Vector3(-7.05f, 1.60f,  -2.95f), new Vector3(-7.05f, 1.35f,  2.40f), 65f),
            ("cafe_u4_04_吧台近景", new Vector3(-7.00f, 1.55f,   1.10f), new Vector3(-6.90f, 1.10f,  3.60f), 60f),
        };

        var camGo = new GameObject("TMP_CafeCam4");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f; cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.68f, 0.80f);
        var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        foreach (var s in shots)
        {
            cam.fieldOfView = s.fov;
            camGo.transform.position = s.pos;
            camGo.transform.LookAt(s.look, Vector3.up);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Dir, s.name + ".png"), tex.EncodeToPNG());
            sb.AppendLine("shot -> " + s.name);
        }
        Object.DestroyImmediate(camGo);

        File.WriteAllText(Path.Combine(Dir, "cafe_build_v4.txt"), sb.ToString());
        File.WriteAllText(Marker, "v4");
        Debug.Log("[CAFE-V4] done");
    }
}
