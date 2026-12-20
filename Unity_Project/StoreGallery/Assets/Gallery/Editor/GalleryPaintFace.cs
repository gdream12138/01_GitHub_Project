using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// CS423 融合工程 —— 验证画的正反面（一次性，改场景但不保存）
[InitializeOnLoad]
public static class GalleryPaintFace
{
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.gallery_paint_face";
    const string Dir = @"D:\CS423期末项目资源\06_Preview\";
    const string Report = Dir + "gallery_paint_face.txt";

    static readonly StringBuilder log = new StringBuilder();

    static GalleryPaintFace()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.update -= Tick;
            EditorApplication.delayCall += () => EditorApplication.update += Tick;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.timeSinceStartup < 8.0) return;

        EditorApplication.update -= Tick;
        try { Run(); }
        catch (Exception e)
        {
            log.AppendLine("异常: " + e);
            File.WriteAllText(Report, log.ToString());
            Debug.LogError("[CS423] GalleryPaintFace 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 画面朝向验证 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);

        var p = UnityEngine.Object.FindObjectsByType<PaintingItem>(FindObjectsInactive.Include)[0];
        var t = p.transform;
        Vector3 pos0 = t.position; Quaternion rot0 = t.rotation;
        log.AppendLine("样本 " + p.name);

        var r = p.GetComponentInChildren<Renderer>();
        if (r != null && r.sharedMaterial != null)
        {
            var m = r.sharedMaterial;
            string cull = m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString() : "无 _Cull";
            string ds = m.HasProperty("_DoubleSidedEnable") ? m.GetFloat("_DoubleSidedEnable").ToString() : "无";
            log.AppendLine("  材质 " + m.name + "  _Cull=" + cull + "  _DoubleSidedEnable=" + ds +
                           "  renderQueue=" + m.renderQueue);
        }

        // 摆到相机正前方 2.2 m
        var cc = t.GetComponent<Collider>();
        if (cc != null) cc.enabled = false;

        t.position = new Vector3(0f, 1.55f, 2.20f);
        t.rotation = Quaternion.identity;                 // 本地 +Z 朝远处 → 看到的是背面
        Shoot("paint_face_A_正Z朝外.png", new Vector3(0f, 1.55f, 0f), new Vector3(0f, 1.55f, 2.20f), 45f);

        t.rotation = Quaternion.Euler(0f, 180f, 0f);      // 本地 +Z 朝相机 → 正面
        Shoot("paint_face_B_转过180.png", new Vector3(0f, 1.55f, 0f), new Vector3(0f, 1.55f, 2.20f), 45f);

        t.position = pos0;
        t.rotation = rot0;
        if (cc != null) cc.enabled = true;

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 画面朝向验证完成（场景未保存）");
    }

    static void Shoot(string file, Vector3 pos, Vector3 target, float vfov)
    {
        var go = new GameObject("__tempcam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = vfov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.08f, 0.09f);
        go.transform.position = pos;
        go.transform.LookAt(target);

        const int W = 1200, H = 1000;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(Dir + file, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
        log.AppendLine("  出图 " + file);
    }
}
