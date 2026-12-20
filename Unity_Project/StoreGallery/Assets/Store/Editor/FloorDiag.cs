// 一次性脚本：地面诊断（俯视 + 斜视 + 列出水平大板）
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FloorDiag
{
    const string Marker = "Assets/Store/.floor_diag_v3";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\floor_unity_log3.txt";

    static FloorDiag() { EditorApplication.delayCall += TryRun; }
    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[FloorDiag] " + s); }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        File.Delete(LogPath);
        try { Run(); } catch (System.Exception e) { Log("FAILED: " + e); }
    }

    static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) { Log("非 Store 场景"); return; }

        // 1) 列出所有水平薄板（可能的遮盖物）
        var list = new List<string>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var b = r.bounds;
            if (b.size.x > 1.5f && b.size.z > 1.5f && b.size.y < 0.8f && b.center.y < 1.2f)
            {
                var m = r.sharedMaterial;
                list.Add($"{r.name} | y={b.center.y:F3} size=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) " +
                         $"| mat={(m == null ? "null" : m.name)} baseMap={(m != null && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "-")}");
            }
        }
        Log("水平薄板数量: " + list.Count);
        foreach (var s in list) Log("  " + s);

        // 2) 地面材质细节
        var floor = GameObject.Find("SM_Floor");
        var fr = floor.GetComponent<Renderer>();
        var fm = fr.sharedMaterial;
        Log($"floor mat={fm.name} shader={fm.shader.name}");
        Log($"  _BaseMap={fm.GetTexture("_BaseMap")} tiling={fm.GetTextureScale("_BaseMap")} offset={fm.GetTextureOffset("_BaseMap")}");
        Log($"  _BaseColor={fm.GetColor("_BaseColor")} _Metallic={fm.GetFloat("_Metallic")} _Smoothness={fm.GetFloat("_Smoothness")}");
        Log($"  keywords={string.Join(",", fm.shaderKeywords)}");
        var uv = floor.GetComponent<MeshFilter>().sharedMesh.uv;
        Log($"  mesh={floor.GetComponent<MeshFilter>().sharedMesh.name} uvCount={uv.Length} sample0={(uv.Length > 0 ? uv[0].ToString() : "-")} sample5={(uv.Length > 5 ? uv[5].ToString() : "-")}");

        // 3) 俯视
        Vector3 c = fr.bounds.center;
        Render("floor_unity_04_俯视", new Vector3(c.x, 8f, c.z + 0.01f), Quaternion.Euler(90f, 0f, 0f), 45f);
        // 4) 斜视全景
        Vector3 p2 = new Vector3(c.x + 5.5f, 3.2f, c.z + 5.0f);
        Render("floor_unity_05_斜视全景", p2, Quaternion.LookRotation((new Vector3(c.x, 0.4f, c.z) - p2).normalized, Vector3.up), 50f);
        // 5) 贴地视点：站在店面里侧，看向货架
        Vector3 p3 = new Vector3(c.x - 1.2f, 1.55f, c.z + 2.4f);
        Render("floor_unity_06_店内站姿", p3, Quaternion.LookRotation(new Vector3(c.x - 1.2f, 0.35f, c.z - 2.8f) - p3, Vector3.up), 60f);
        Log("DONE");
    }

    static void Render(string name, Vector3 pos, Quaternion rot, float fov)
    {
        var go = new GameObject("__DiagCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(pos, rot);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 300f;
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
        Log("rendered " + name);
    }
}
