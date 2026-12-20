// 地面预览 v4：用工程真实坐标（门 z=-3.15，收银台 x≈-2.7）
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FloorShotV4
{
    const string Marker = "Assets/Store/.floor_shot_v4";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\floor_unity_log4.txt";

    static FloorShotV4() { EditorApplication.delayCall += TryRun; }
    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[FloorShot] " + s); }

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

        Shoot("floor_unity_A_卖场广角", new Vector3(3.0f, 1.55f, 2.60f), new Vector3(-2.2f, 0.35f, -2.4f), 62f);
        Shoot("floor_unity_B_门口向内", new Vector3(0.9f, 1.55f, -2.60f), new Vector3(0.4f, 0.55f, 2.60f), 62f);
        Shoot("floor_unity_C_低头看地", new Vector3(1.2f, 1.55f, 0.20f), new Vector3(0.2f, 0.00f, -1.60f), 55f);
        Shoot("floor_unity_D_走道侧看", new Vector3(-1.6f, 1.50f, 1.20f), new Vector3(2.6f, 0.10f, -1.20f), 60f);
        Log("DONE");
    }

    static void Shoot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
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
        File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        Log("shot " + name);
    }
}
