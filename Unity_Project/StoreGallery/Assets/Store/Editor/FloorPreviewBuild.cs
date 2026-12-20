// 一次性脚本：用地面的真实相机位置渲染地面预览（marker: Assets/Store/.floor_preview_v2）
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FloorPreviewBuild
{
    const string Marker = "Assets/Store/.floor_preview_v2";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\floor_unity_log2.txt";

    static FloorPreviewBuild() { EditorApplication.delayCall += TryRun; }

    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[FloorPrev] " + s); }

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
        if (scene.path != ScenePath) { Log("非 Store 场景: " + scene.path); return; }

        var floorGO = GameObject.Find("SM_Floor");
        var floorR = floorGO.GetComponent<Renderer>();
        var b = floorR.bounds;
        Log($"floor bounds center={b.center} size={b.size}");

        Camera src = Camera.main;
        if (src == null)
        {
            var all = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            Log("Camera.main 为空，场景内相机数=" + all.Length);
            foreach (var c in all) Log("  cam: " + c.name + " @ " + c.transform.position + " tag=" + c.tag);
            if (all.Length > 0) src = all[0];
        }
        Vector3 eye = src != null ? src.transform.position : new Vector3(0f, 1.6f, 2.4f);
        Quaternion rot = src != null ? src.transform.rotation : Quaternion.identity;
        Log($"基准视点 pos={eye} rot={rot.eulerAngles}");

        var matLog = floorR.sharedMaterial != null ? floorR.sharedMaterial.name : "null";
        Log("地面材质: " + matLog + " baseMap=" +
            (floorR.sharedMaterial != null && floorR.sharedMaterial.GetTexture("_BaseMap") != null
                ? floorR.sharedMaterial.GetTexture("_BaseMap").name : "null"));

        // 1) 玩家视点原样
        Render("floor_unity_01_玩家视点", eye, rot, 60f);
        // 2) 低头看地
        Render("floor_unity_02_低头看地", eye, rot * Quaternion.Euler(25f, 0f, 0f), 60f);
        // 3) 店中央俯视
        Vector3 mid = new Vector3(b.center.x - 0.6f, 1.45f, b.center.z + 2.2f);
        Vector3 look = new Vector3(b.center.x - 0.9f, 0.0f, b.center.z - 2.4f);
        Render("floor_unity_03_店中央看地", mid, Quaternion.LookRotation((look - mid).normalized, Vector3.up), 55f);
        Log("DONE");
    }

    static void Render(string name, Vector3 pos, Quaternion rot, float fov)
    {
        var go = new GameObject("__PrevCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(pos, rot);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 200f;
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
