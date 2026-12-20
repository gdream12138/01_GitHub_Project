using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// CS423 融合工程 —— 画廊背包：一次性铺设 + Play 模式自检
//   phase0 把 GalleryBackpack 组件放进 SampleScene 并保存
//   phase2 进 Play：收 3 幅 → 开面板（截图）→ 放回 1 幅（截图）→ 关面板
// 注意：编辑器失焦时 Play 会被节流，所有等待用 Time.time，并且置 runInBackground。
[InitializeOnLoad]
public static class GalleryBackpackBuild
{
    const string ScenePath = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Gallery/.gallery_bp_build";
    const string PhaseFile = "Assets/Gallery/.gallery_bp_build_phase";
    const string Report = @"D:\CS423期末项目资源\06_Preview\gallery_backpack_build.txt";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";

    static bool busy;
    static bool runBgSet;
    static bool tested;

    static GalleryBackpackBuild()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.update += Tick;
    }

    static void Log(string s)
    {
        File.AppendAllText(Report, s + Environment.NewLine);
        Debug.Log("[CS423][bp] " + s);
    }

    static int ReadPhase(out float game)
    {
        game = 0f;
        if (!File.Exists(PhaseFile)) return 0;
        var p = File.ReadAllText(PhaseFile).Split(';');
        if (p.Length < 2) return 0;
        int.TryParse(p[0], out int ph);
        float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out game);
        return ph;
    }

    static void WritePhase(int ph, float game)
    {
        File.WriteAllText(PhaseFile, ph + ";" + game.ToString("F3", CultureInfo.InvariantCulture));
    }

    static void Tick()
    {
        if (busy) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        busy = true;
        try
        {
            int ph = ReadPhase(out float g0);
            bool playing = EditorApplication.isPlaying;
            float now = playing ? Time.time : 0f;

            switch (ph)
            {
                case 0:
                    if (playing) break;
                    if (EditorApplication.timeSinceStartup < 8.0) break;
                    Directory.CreateDirectory(OutDir);
                    File.WriteAllText(Report, "=== 画廊背包铺设 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===\n");
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

                    var host = GameObject.Find("GalleryBackpack");
                    if (host == null) { host = new GameObject("GalleryBackpack"); Log("新建节点 GalleryBackpack"); }
                    var bp0 = host.GetComponent<GalleryBackpack>();
                    if (bp0 == null) { bp0 = host.AddComponent<GalleryBackpack>(); Log("挂上 GalleryBackpack 组件"); }
                    else Log("GalleryBackpack 组件已存在，复用");

                    int paintCount = UnityEngine.Object.FindObjectsByType<PaintingItem>(FindObjectsSortMode.None).Length;
                    Log("场景内画作数量 = " + paintCount);
                    Log("相机 = " + (Camera.main != null ? Camera.main.name : "缺失"));

                    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                    Log("场景已保存");
                    WritePhase(1, 0f);
                    break;

                case 1:
                    if (playing) break;
                    WritePhase(2, 0f);
                    Log("进入 Play 模式");
                    EditorApplication.EnterPlaymode();
                    break;

                case 2:
                    if (!playing) break;
                    if (!runBgSet) { Application.runInBackground = true; runBgSet = true; }
                    if (tested) break;
                    if (now < 2.5f) break;
                    tested = true;
                    RunChecks();
                    WritePhase(3, now);
                    Log("退出 Play 模式");
                    EditorApplication.ExitPlaymode();
                    break;

                case 3:
                    if (playing) break;
                    File.WriteAllText(Marker, DateTime.Now.ToString("s"));
                    File.Delete(PhaseFile);
                    EditorApplication.update -= Tick;
                    Log("=== 自检结束 ===");
                    break;
            }
        }
        catch (Exception e)
        {
            Log("异常：" + e);
            try { EditorApplication.ExitPlaymode(); } catch { }
            File.WriteAllText(Marker + ".failed", e.ToString());
        }
        finally
        {
            busy = false;
        }
    }

    static void RunChecks()
    {
        var bp = UnityEngine.Object.FindFirstObjectByType<GalleryBackpack>();
        if (bp == null) { Log("失败：Play 场景里找不到 GalleryBackpack"); return; }
        Log("背包实例 = " + bp.name + "  初始数量 = " + bp.Count + "  面板激活 = " + bp.PanelActive);

        var all = UnityEngine.Object.FindObjectsByType<PaintingItem>(FindObjectsSortMode.None);
        Log("画作数量 = " + all.Length);
        if (all.Length < 3) { Log("失败：画作不足 3 幅，无法测试"); return; }

        var cam = Camera.main;
        if (cam == null) { Log("失败：没有主相机"); return; }

        // 按离相机远近排序，取最近的三幅做测试（视线射线更容易命中）
        Array.Sort(all, (a, b) => Vector3.Distance(cam.transform.position, a.transform.position)
            .CompareTo(Vector3.Distance(cam.transform.position, b.transform.position)));

        // [0] 没对准任何画时按 F，应当不收入
        cam.transform.rotation = Quaternion.Euler(-89f, 0f, 0f);
        bool r0 = bp.StoreCurrent();
        Log("[0] 朝天按 F → 返回 " + r0 + " 数量 " + bp.Count + "（期望 False / 0）" + ((!r0 && bp.Count == 0) ? " OK" : " 失败"));

        // [1] 用视线对准画，走 F 的真实代码路径
        var picks = new PaintingItem[3];
        var homes = new Vector3[3];
        var scales = new Vector3[3];
        int got = 0;
        for (int i = 0; i < all.Length && got < 3; i++)
        {
            var p = all[i];
            if (p == null || p.IsStored) continue;
            cam.transform.rotation = Quaternion.LookRotation(p.transform.position - cam.transform.position);
            bool ok = bp.StoreCurrent();
            Log("   对准《" + p.title + "》按 F → " + ok + " 数量 " + bp.Count);
            if (ok) { picks[got] = p; homes[got] = p.HomePosition; scales[got] = p.HomeScale; got++; }
        }
        Log("[1] 视线射线 + F 收入 " + got + "/3 幅，数量 " + bp.Count + ((got == 3 && bp.Count == 3) ? " OK" : " 失败"));
        if (got == 0) { Log("失败：F 路径一幅都没收进来，后续检查跳过"); return; }

        for (int i = 0; i < got; i++)
            Log("    《" + picks[i].title + "》 stored=" + picks[i].IsStored +
                " 场景内激活=" + picks[i].gameObject.activeSelf +
                ((picks[i].IsStored && !picks[i].gameObject.activeSelf) ? " OK" : " 失败"));

        // [2] 打开面板
        bp.Open();
        Log("[2] 面板 open=" + bp.IsOpen + " 激活=" + bp.PanelActive + " 可见缩略图 " + bp.VisibleThumbCount() +
            ((bp.PanelActive && bp.VisibleThumbCount() == got) ? " OK" : " 失败"));
        Shoot("gallery_bp_01_背包面板.png");

        // [3] 放回第 2 幅
        bool back = bp.ReturnStored(1);
        var p1 = picks[1];
        float err = Vector3.Distance(p1.transform.position, homes[1]);
        float serr = Vector3.Distance(p1.transform.localScale, scales[1]);
        Log("[3] 放回《" + p1.title + "》 返回=" + back + " 激活=" + p1.gameObject.activeSelf +
            " stored=" + p1.IsStored + " 位置误差 " + err.ToString("F3") + "m 剩余 " + bp.Count +
            ((back && p1.gameObject.activeSelf && !p1.IsStored && err < 0.01f && bp.Count == got - 1) ? " OK" : " 失败"));
        Log("    原始缩放 " + scales[1].ToString("F4") + " → 放回后 " + p1.transform.localScale.ToString("F4") +
            " 误差 " + serr.ToString("F5") + (serr < 0.0001f ? " OK" : " 失败"));
        Shoot("gallery_bp_02_放回后.png");

        // [4] 关面板
        bp.Close();
        Log("[4] 关闭面板 激活=" + bp.PanelActive + "（期望 False）" + (!bp.PanelActive ? " OK" : " 失败"));

        // [5] 再把剩下两幅放回，验证能清空
        while (bp.Count > 0) bp.ReturnStored(0);
        Log("[5] 清空后数量 = " + bp.Count + (bp.Count == 0 ? " OK" : " 失败") +
            "；p0 激活=" + picks[0].gameObject.activeSelf);
    }

    static int CountThumbs(PaintingItem[] all)
    {
        int n = 0;
        foreach (var p in all) if (p.ThumbnailTexture != null) n++;
        return n;
    }

    static void Shoot(string file)
    {
        var cam = Camera.main;
        if (cam == null) { Log("截图失败：没有主相机"); return; }
        var go = new GameObject("BpShotCam");
        var c = go.AddComponent<Camera>();
        c.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
        c.fieldOfView = 60f;
        c.clearFlags = CameraClearFlags.Skybox;
        c.nearClipPlane = 0.02f;
        c.farClipPlane = cam.farClipPlane;

        var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32);
        c.targetTexture = rt;
        c.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
        UnityEngine.Object.Destroy(tex);
        UnityEngine.Object.Destroy(rt);
        UnityEngine.Object.Destroy(go);
        Log("截图 → " + file);
    }
}
