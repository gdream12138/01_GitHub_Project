// 一次性脚本：天花（矿棉板）+ 灯板（磨砂扩散 + 自发光）接入 Unity
// marker: Assets/Store/.ceiling_mat_v1
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class CeilingMatBuild
{
    const string Marker = "Assets/Store/.ceiling_mat_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string CeilTex = "Assets/Store/Textures/Ceiling/T_Ceiling_Mineral_BaseColor.png";
    const string PanelTex = "Assets/Store/Textures/Ceiling/T_LightPanel_Diffuser_Emission.png";
    const string CeilMat = "Assets/Store/Materials/M_Ceiling_Mineral.mat";
    const string PanelMat = "Assets/Store/Materials/M_LightPanel_Diffuser.mat";
    const string MeshDir = "Assets/Store/Models/Ceiling";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\ceiling_unity_log.txt";
    const float CeilTile = 1.2f;

    static readonly string[] Panels = {
        "SM_LightPanel_01", "SM_LightPanel_02", "SM_LightPanel_03", "SM_LightPanel_04"
    };

    static CeilingMatBuild() { EditorApplication.delayCall += TryRun; }
    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[CeilMat] " + s); }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        File.Delete(LogPath);
        try { Run(); } catch (System.Exception e) { Log("FAILED: " + e); }
    }

    static Texture2D ImportTex(string path, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Log("导入器缺失: " + path); return null; }
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = srgb;
        imp.alphaSource = TextureImporterAlphaSource.None;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Trilinear;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 4;
        imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Mesh MeshWithUV(GameObject go, System.Func<Vector3, Vector2> uvFromWorld, string suffix)
    {
        var mf = go.GetComponent<MeshFilter>();
        var mesh = mf.sharedMesh;
        var uvs = mesh.uv;
        Vector2 mn = Vector2.positiveInfinity, mx = Vector2.negativeInfinity;
        foreach (var uv in uvs) { mn = Vector2.Min(mn, uv); mx = Vector2.Max(mx, uv); }
        if (uvs.Length > 0 && (mx - mn).magnitude > 0.05f) return null; // 已有可用 UV

        var copy = Object.Instantiate(mesh);
        copy.name = mesh.name + suffix;
        var verts = copy.vertices;
        var nuv = new Vector2[copy.vertexCount];
        for (int i = 0; i < nuv.Length; i++)
            nuv[i] = uvFromWorld(go.transform.TransformPoint(verts[i]));
        copy.uv = nuv;
        copy.RecalculateBounds();
        Directory.CreateDirectory(MeshDir);
        string path = MeshDir + "/" + go.name + suffix + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(copy, path);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    static void Run()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath) { Log("非 Store 场景"); return; }

        var ceilTex = ImportTex(CeilTex, true);
        var panelTex = ImportTex(PanelTex, true);
        if (ceilTex == null || panelTex == null) { Log("贴图导入失败"); return; }
        Log($"贴图: ceiling={ceilTex.width} panel={panelTex.width}");

        var shader = Shader.Find("Universal Render Pipeline/Lit");

        // ── 天花 ──
        var ceilGO = GameObject.Find("SM_Ceiling");
        if (ceilGO != null)
        {
            var m = MeshWithUV(ceilGO, w => new Vector2(w.x / CeilTile, w.z / CeilTile), "_CeilUV");
            if (m != null) { ceilGO.GetComponent<MeshFilter>().sharedMesh = m; Log("天花网格已生成 UV"); }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(CeilMat);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, CeilMat); }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", ceilTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.06f);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.DisableKeyword("_METALLICGLOSSMAP");
            mat.SetTexture("_MetallicGlossMap", null);
            EditorUtility.SetDirty(mat);
            ceilGO.GetComponent<MeshRenderer>().sharedMaterial = mat;
            EditorUtility.SetDirty(ceilGO.GetComponent<MeshRenderer>());
            Log("天花材质: " + CeilMat);
        }
        else Log("找不到 SM_Ceiling");

        // ── 灯板 ──
        var pmat = AssetDatabase.LoadAssetAtPath<Material>(PanelMat);
        if (pmat == null) { pmat = new Material(shader); AssetDatabase.CreateAsset(pmat, PanelMat); }
        pmat.shader = shader;
        pmat.SetColor("_BaseColor", new Color(0.95f, 0.95f, 0.92f));
        pmat.SetFloat("_Metallic", 0f);
        pmat.SetFloat("_Smoothness", 0.78f);
        pmat.SetTexture("_EmissionMap", panelTex);
        pmat.SetTextureScale("_EmissionMap", Vector2.one);
        pmat.SetColor("_EmissionColor", new Color(1.0f, 0.97f, 0.92f) * 2.2f);
        pmat.EnableKeyword("_EMISSION");
        pmat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(pmat);

        foreach (var n in Panels)
        {
            var go = GameObject.Find(n);
            if (go == null) { Log("找不到 " + n); continue; }
            // 灯板贴图需要 0-1 铺满整块面板：按面板包围盒归一
            var mf = go.GetComponent<MeshFilter>();
            var b = mf.sharedMesh.bounds;
            Vector3 min = b.min, size = b.size;
            var m = MeshWithUV(go,
                w =>
                {
                    var local = go.transform.InverseTransformPoint(w);
                    return new Vector2((local.x - min.x) / Mathf.Max(size.x, 1e-5f),
                                       (local.z - min.z) / Mathf.Max(size.z, 1e-5f));
                }, "_PanelUV");
            if (m != null) { mf.sharedMesh = m; Log(n + " 网格已生成 UV"); }
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = pmat;
            EditorUtility.SetDirty(mr);
        }
        AssetDatabase.SaveAssets();

        // 检查 _EMISSION 关键字是否真的落盘
        AssetDatabase.Refresh();
        var check = AssetDatabase.LoadAssetAtPath<Material>(PanelMat);
        Log("emission keyword 落盘: " + (check != null && check.IsKeywordEnabled("_EMISSION")) +
            " | GI flags=" + (check != null ? check.globalIlluminationFlags.ToString() : "-"));

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Log("场景已保存");

        Shoot("ceil_unity_01_仰视", new Vector3(0.8f, 1.45f, 1.9f), new Vector3(-1.2f, 2.75f, -1.0f), 40f);
        Shoot("ceil_unity_02_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.55f, 1.75f, 2.60f), 62f);
        Shoot("ceil_unity_03_卖场广角", new Vector3(3.0f, 1.55f, 2.60f), new Vector3(-2.2f, 1.10f, -2.4f), 62f);
        Log("DONE");
    }

    static void Shoot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CeilCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 200f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderType = CameraRenderType.Base;
        int w = 1100, h = 720;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        Log("shot " + name);
    }
}
