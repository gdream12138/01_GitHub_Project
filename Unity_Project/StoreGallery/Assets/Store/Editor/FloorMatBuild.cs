// 一次性脚本：把 Blender 版深灰砖地面接入 Unity（贴图导入 + URP 材质 + UV 尺度校正 + 预览渲染）
// marker: Assets/Store/.floor_mat_v1
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FloorMatBuild
{
    const string Marker = "Assets/Store/.floor_mat_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string TexDir = "Assets/Store/Textures/Floor";
    const string BasePath = TexDir + "/T_Floor_DarkTile_BaseColor.png";
    const string MaskPath = TexDir + "/T_Floor_DarkTile_Mask.png";
    const string MatPath = "Assets/Store/Materials/M_Floor_DarkTile.mat";
    const string MeshDir = "Assets/Store/Models/Floor";
    const string MeshPath = MeshDir + "/SM_Floor_Mesh.asset";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\floor_unity_log.txt";
    const float TileMeters = 1.2f;

    static FloorMatBuild() { EditorApplication.delayCall += TryRun; }

    static void Log(string s)
    {
        File.AppendAllText(LogPath, s + "\n");
        Debug.Log("[FloorMat] " + s);
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        File.Delete(LogPath);
        try { Run(); }
        catch (System.Exception e) { Log("FAILED: " + e); }
    }

    static void Run()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            Log("当前打开的不是 Store 场景 (" + active.path + ")，先切到 Store 再执行。");
            return;
        }

        // ── 1. 贴图导入设置 ──
        ConfigureTex(BasePath, true);
        ConfigureTex(MaskPath, false);

        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BasePath);
        var maskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath);
        if (baseTex == null || maskTex == null) { Log("贴图导入失败"); return; }
        Log($"贴图就绪 base={baseTex.width}x{baseTex.height} mask={maskTex.width}x{maskTex.height}");

        // ── 2. 找地面 ──
        var floor = GameObject.Find("SM_Floor");
        if (floor == null) { Log("找不到 SM_Floor"); return; }
        var mr = floor.GetComponent<MeshRenderer>();
        var mf = floor.GetComponent<MeshFilter>();
        if (mr == null || mf == null || mf.sharedMesh == null) { Log("地面缺少 MeshRenderer/MeshFilter"); return; }
        Log("原材质: " + string.Join(",", mr.sharedMaterials.Select(m => m == null ? "null" : m.name)));

        // ── 3. UV 尺度 ──
        Vector2 tiling = Vector2.one;
        var mesh = mf.sharedMesh;
        var uvs = mesh.uv;
        Vector2 uvMin = Vector2.positiveInfinity, uvMax = Vector2.negativeInfinity;
        foreach (var uv in uvs) { uvMin = Vector2.Min(uvMin, uv); uvMax = Vector2.Max(uvMax, uv); }
        Vector2 span = uvs.Length > 0 ? uvMax - uvMin : Vector2.zero;
        Vector3 size = Vector3.Scale(mesh.bounds.size, floor.transform.lossyScale);
        Log($"mesh={mesh.name} verts={mesh.vertexCount} uv={(uvs.Length > 0)} uvSpan={span} worldSize={size}");

        bool uvUsable = uvs.Length > 0 && span.x > 0.05f && span.y > 0.05f;
        if (uvUsable)
        {
            tiling = new Vector2(size.x / TileMeters / span.x, size.z / TileMeters / span.y);
            Log($"沿用网格 UV，tiling={tiling}");
        }
        else
        {
            // 网格没有可用 UV：生成一份按世界尺度重算 UV 的网格副本
            Directory.CreateDirectory(MeshDir);
            var copy = Object.Instantiate(mesh);
            copy.name = mesh.name + "_FloorUV";
            var nuv = new Vector2[copy.vertexCount];
            for (int i = 0; i < nuv.Length; i++)
            {
                var v = copy.vertices[i];
                nuv[i] = new Vector2(v.x / TileMeters, v.z / TileMeters);
            }
            copy.uv = nuv;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing != null) { AssetDatabase.DeleteAsset(MeshPath); }
            AssetDatabase.CreateAsset(copy, MeshPath);
            AssetDatabase.SaveAssets();
            mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            Log("网格无 UV，已生成 " + MeshPath + " 并赋给 MeshFilter");
        }

        // ── 4. 材质 ──
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) { Log("找不到 URP Lit shader"); return; }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        mat.shader = shader;
        mat.SetTexture("_BaseMap", baseTex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 1f);
        mat.SetFloat("_SmoothnessTextureChannel", 0f);
        mat.SetTexture("_MetallicGlossMap", maskTex);
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.SetFloat("_EnvironmentReflections", 1f);
        mat.SetTextureScale("_BaseMap", tiling);
        mat.SetTextureOffset("_BaseMap", Vector2.zero);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);

        mr.sharedMaterial = mat;
        EditorUtility.SetDirty(mr);
        Log("材质已赋给 SM_Floor: " + MatPath);

        // ── 5. 保存场景 ──
        EditorSceneManager.MarkSceneDirty(active);
        EditorSceneManager.SaveScene(active);
        AssetDatabase.SaveAssets();
        Log("场景已保存");

        // ── 6. 预览渲染 ──
        RenderPreview("floor_unity_01_广角", new Vector3(3.3f, 1.58f, 2.45f), new Vector3(-1.6f, 0.35f, -2.6f), 30f);
        RenderPreview("floor_unity_02_地面前景", new Vector3(2.2f, 0.95f, 1.9f), new Vector3(-0.8f, 0.02f, -0.6f), 26f);
        RenderPreview("floor_unity_03_入口", new Vector3(-0.6f, 1.6f, 2.6f), new Vector3(0.4f, 0.6f, -2.6f), 28f);
        Log("DONE");
    }

    static void ConfigureTex(string path, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { Log("导入器缺失: " + path); return; }
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = srgb;
        imp.alphaSource = srgb ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = false;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Trilinear;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 4;
        imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
    }

    static void RenderPreview(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__FloorPreviewCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 100f;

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

        Directory.CreateDirectory(PreviewDir);
        File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        Log("rendered " + name);
    }
}
