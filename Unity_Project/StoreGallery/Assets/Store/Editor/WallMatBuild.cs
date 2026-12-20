// 一次性脚本：把 Blender 版墙面方案 A 接入 Unity（贴图 + URP 材质 + 墙面 UV 重算 + 预览）
// marker: Assets/Store/.wall_mat_v1
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class WallMatBuild
{
    const string Marker = "Assets/Store/.wall_mat_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string TexPath = "Assets/Store/Textures/Wall/T_Wall_A_BaseColor.png";
    const string MatPath = "Assets/Store/Materials/M_Wall_Paint.mat";
    const string MeshDir = "Assets/Store/Models/Wall";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\wall_unity_log.txt";
    const float TileU = 1.2f;
    const float WallH = 2.8f;
    const float Smooth = 0.12f;   // 1 - 0.88 粗糙度

    static readonly string[] Walls = {
        "SM_Wall_Back", "SM_Wall_Front_L", "SM_Wall_Front_R",
        "SM_Wall_Front_Lintel", "SM_Wall_Left", "SM_Wall_Right"
    };

    static WallMatBuild() { EditorApplication.delayCall += TryRun; }
    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[WallMat] " + s); }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        File.Delete(LogPath);
        try { Run(); } catch (System.Exception e) { Log("FAILED: " + e); }
    }

    static void Run()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath) { Log("非 Store 场景"); return; }

        // 1) 贴图导入
        var imp = AssetImporter.GetAtPath(TexPath) as TextureImporter;
        if (imp == null) { Log("贴图导入器缺失: " + TexPath); return; }
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = true;
        imp.alphaSource = TextureImporterAlphaSource.None;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Trilinear;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 4;
        imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        Log("贴图: " + tex.width + "x" + tex.height);

        // 2) 材质
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, MatPath); }
        mat.shader = shader;
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", Smooth);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.SetFloat("_EnvironmentReflections", 1f);
        mat.SetTextureScale("_BaseMap", Vector2.one);
        mat.SetTextureOffset("_BaseMap", Vector2.zero);
        mat.DisableKeyword("_METALLICGLOSSMAP");
        mat.DisableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetTexture("_MetallicGlossMap", null);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        Log("材质就绪: " + MatPath);

        // 3) 逐面重算 UV + 赋材质
        Directory.CreateDirectory(MeshDir);
        int ok = 0;
        foreach (var name in Walls)
        {
            var go = GameObject.Find(name);
            if (go == null) { Log("找不到 " + name); continue; }
            var mf = go.GetComponent<MeshFilter>();
            var mr = go.GetComponent<MeshRenderer>();
            if (mf == null || mr == null || mf.sharedMesh == null) { Log("缺 Mesh: " + name); continue; }

            var mesh = mf.sharedMesh;
            var uvs = mesh.uv;
            Vector2 mn = Vector2.positiveInfinity, mx = Vector2.negativeInfinity;
            foreach (var uv in uvs) { mn = Vector2.Min(mn, uv); mx = Vector2.Max(mx, uv); }
            bool usable = uvs.Length > 0 && (mx - mn).magnitude > 0.05f;

            if (!usable)
            {
                var copy = Object.Instantiate(mesh);
                copy.name = mesh.name + "_WallUV";
                var verts = copy.vertices;
                var nuv = new Vector2[copy.vertexCount];
                // 判断这面墙的长轴
                var bb = mesh.bounds;
                bool alongX = bb.size.x >= bb.size.z;
                for (int i = 0; i < nuv.Length; i++)
                {
                    var w = go.transform.TransformPoint(verts[i]);
                    float u = (alongX ? w.x : w.z) / TileU;
                    float v = w.y / WallH;
                    nuv[i] = new Vector2(u, v);
                }
                copy.uv = nuv;
                copy.RecalculateBounds();
                string path = MeshDir + "/" + name + "_Mesh.asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(copy, path);
                AssetDatabase.SaveAssets();
                mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                Log(name + " 无可用 UV → 已生成 " + path);
            }
            else
            {
                Vector3 size = Vector3.Scale(mesh.bounds.size, go.transform.lossyScale);
                var tiling = new Vector2(size.x / TileU / (mx.x - mn.x), size.y / WallH / (mx.y - mn.y));
                mat.SetTextureScale("_BaseMap", tiling);
                Log(name + " 沿用 UV，tiling=" + tiling + "（注意：所有墙面共用同一 tiling）");
            }

            mr.sharedMaterial = mat;
            EditorUtility.SetDirty(mr);
            ok++;
        }
        Log("已赋材质墙面数: " + ok);

        // 4) 保存
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Log("场景已保存");

        // 5) 预览
        Shoot("wall_unity_01_卖场广角", new Vector3(3.0f, 1.55f, 2.60f), new Vector3(-2.2f, 0.35f, -2.4f), 62f);
        Shoot("wall_unity_02_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.4f, 0.55f, 2.60f), 62f);
        Shoot("wall_unity_03_走道侧看", new Vector3(-1.6f, 1.50f, 1.20f), new Vector3(2.6f, 0.10f, -1.20f), 60f);
        Log("DONE");
    }

    static void Shoot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__WallShotCam");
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
