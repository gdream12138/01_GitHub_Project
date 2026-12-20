// CS423 融合工程 —— 画廊出生点与 CC 统一（一次性，第二版）
// 1) 出生点：站在广场内、面朝「GalleryPaintings」中心（即画廊主体/长廊方向），并用向下射线贴地
// 2) CharacterController 统一成便利店的 1.7 / 0.375 / center.y 0.85
// 3) 带天空盒重拍 4 张验收图
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class GallerySetup2
{
    const string ScenePath = "Assets/Gallery/Scenes/SampleScene.unity";
    const string MarkerRel = "Assets/Gallery/.gallery_setup2";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string ReportPath = @"D:\CS423期末项目资源\06_Preview\gallery_setup2.txt";

    static double deadline;
    static bool started;

    static GallerySetup2()
    {
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel))) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (started) return;
        if (EditorApplication.timeSinceStartup > deadline) { EditorApplication.update -= Poll; Debug.Log("[CS423] GallerySetup2 超时未执行"); return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        started = true;
        EditorApplication.update -= Poll;
        try { Run(); }
        catch (Exception e) { Debug.LogError("[CS423] GallerySetup2 异常: " + e); }
    }

    [MenuItem("Tools/CS423/画廊出生点与CC统一")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== 画廊出生点与CC统一 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        sb.AppendLine("场景: " + scene.path);

        // ---- 广场中心 ----
        var plazaPts = new List<Vector3>();
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name.StartsWith("Plaza")) plazaPts.Add(t.position);
        Vector3 plaza = Avg(plazaPts);
        sb.AppendLine(string.Format("广场中心({0:F2},{1:F2},{2:F2}) 采样{3}", plaza.x, plaza.y, plaza.z, plazaPts.Count));

        // ---- 画廊主体中心（画作）----
        var paintPts = new List<Vector3>();
        GameObject paintRoot = null;
        foreach (var go in scene.GetRootGameObjects()) if (go.name == "GalleryPaintings") paintRoot = go;
        if (paintRoot != null)
            foreach (Transform c in paintRoot.transform) paintPts.Add(c.position);
        Vector3 paintings = Avg(paintPts);
        sb.AppendLine(string.Format("画作中心({0:F2},{1:F2},{2:F2}) 采样{3}", paintings.x, paintings.y, paintings.z, paintPts.Count));

        // ---- 求出生点：从广场中心朝画作方向内移 2m ----
        Vector3 dir = paintings - plaza; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
        dir.Normalize();
        Vector3 candidate = plaza + dir * 2.0f;
        candidate.y = 50f; // 从高处往下打射线贴地
        Vector3 ground = candidate;
        RaycastHit hit;
        if (Physics.Raycast(candidate, Vector3.down, out hit, 200f, ~0, QueryTriggerInteraction.Ignore))
        {
            ground = hit.point;
            sb.AppendLine(string.Format("向下射线命中: {0} 法线{1} 距离{2:F2}", hit.collider.name, hit.normal.ToString("F2"), hit.distance));
        }
        else sb.AppendLine("!! 向下射线未命中，改用 y=0.05");
        Vector3 spawn = new Vector3(ground.x, ground.y + 0.05f, ground.z);
        sb.AppendLine(string.Format("出生点({0:F2},{1:F2},{2:F2}) 朝向({3:F2},0,{4:F2})", spawn.x, spawn.y, spawn.z, dir.x, dir.z));

        // ---- 挪 rig + 统一 CC ----
        GameObject rig = null;
        foreach (var go in scene.GetRootGameObjects()) if (go.name == "XR Origin (XR Rig)") rig = go;
        if (rig == null) { sb.AppendLine("!! 未找到 rig"); }
        else
        {
            rig.transform.position = spawn;
            rig.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            sb.AppendLine("rig 朝向 euler=" + rig.transform.rotation.eulerAngles.ToString("F1"));

            var ccs = rig.GetComponentsInChildren<CharacterController>(true);
            foreach (var cc in ccs)
            {
                sb.AppendLine(string.Format("  CC 原值: h={0} r={1} center.y={2}", cc.height, cc.radius, cc.center.y));
                cc.height = 1.7f;
                cc.radius = 0.375f;
                cc.center = new Vector3(0f, 0.85f, 0f);
                sb.AppendLine(string.Format("  CC 现值: h={0} r={1} center.y={2}", cc.height, cc.radius, cc.center.y));
            }
            if (ccs.Length == 0) sb.AppendLine("  !! rig 下没有 CharacterController");

            var cam = rig.GetComponentInChildren<Camera>();
            if (cam != null) sb.AppendLine("  相机世界坐标=" + cam.transform.position.ToString("F2"));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        sb.AppendLine("场景保存 = " + EditorSceneManager.SaveScene(scene));
        sb.AppendLine("根对象数 = " + scene.GetRootGameObjects().Length);

        // ---- 出图 ----
        Directory.CreateDirectory(PreviewDir);
        var eye = spawn + Vector3.up * 1.65f;
        var fwd = dir;
        Shoot("gallery_spawn_01_出生视角.png", eye, eye + fwd * 8f, 60f);
        Shoot("gallery_spawn_02_回望.png", eye, eye - fwd * 8f, 60f);
        Shoot("gallery_spawn_03_俯瞰.png", spawn + new Vector3(0f, 15f, 0f) - fwd * 8f, spawn, 60f);
        Shoot("gallery_spawn_04_左望.png", eye, eye + Vector3.Cross(Vector3.up, fwd) * 8f, 60f);

        File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), MarkerRel), "done", Encoding.UTF8);
        File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[CS423] GallerySetup2 完成\n" + sb.ToString());
    }

    static Vector3 Avg(List<Vector3> pts)
    {
        if (pts.Count == 0) return Vector3.zero;
        Vector3 s = Vector3.zero;
        foreach (var p in pts) s += p;
        return s / pts.Count;
    }

    static void Shoot(string file, Vector3 pos, Vector3 target, float vfov)
    {
        var go = new GameObject("__shot_cam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = vfov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 500f;
        cam.clearFlags = CameraClearFlags.Skybox;
        go.transform.position = pos;
        go.transform.LookAt(target, Vector3.up);
        var rt = new RenderTexture(1600, 1000, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(PreviewDir, file), tex.EncodeToPNG());
        rt.Release();
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }
}
