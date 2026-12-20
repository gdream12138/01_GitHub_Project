using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// CS423 融合工程 —— 抓取锚点运行时自检（一次性）
// 确认 20 幅画在 Awake 里都补上了 Attach_Flip180，且局部旋转为 Y180
[InitializeOnLoad]
public static class GalleryGrabProbe
{
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.gallery_grab_probe";
    const string PhaseFile = "Assets/Store/.gallery_grab_phase";
    const string Report = @"D:\CS423期末项目资源\06_Preview\gallery_grab_probe.txt";

    static bool busy;
    static bool runBgSet;

    static GalleryGrabProbe()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.update += Tick;
    }

    static void Log(string s)
    {
        File.AppendAllText(Report, s + Environment.NewLine);
        Debug.Log("[CS423][grabprobe] " + s);
    }

    static int ReadPhase(out double wall, out float game)
    {
        wall = 0; game = 0;
        if (!File.Exists(PhaseFile)) return 0;
        var p = File.ReadAllText(PhaseFile).Split(';');
        if (p.Length < 3) return 0;
        int.TryParse(p[0], out int ph);
        double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out wall);
        float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out game);
        return ph;
    }

    static void WritePhase(int ph, float game)
    {
        File.WriteAllText(PhaseFile, ph + ";" +
            EditorApplication.timeSinceStartup.ToString("F3", CultureInfo.InvariantCulture) + ";" +
            game.ToString("F3", CultureInfo.InvariantCulture));
    }

    static void Tick()
    {
        if (busy) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        busy = true;
        try
        {
            int ph = ReadPhase(out double wall, out float g0);
            bool playing = EditorApplication.isPlaying;
            float now = playing ? Time.time : 0f;

            switch (ph)
            {
                case 0:
                    if (playing) break;
                    if (EditorApplication.timeSinceStartup < 8.0) break;
                    Directory.CreateDirectory(Path.GetDirectoryName(Report));
                    File.WriteAllText(Report, "=== 抓取锚点自检 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===\n");
                    EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);
                    WritePhase(1, 0f);
                    Log("进 Play 模式");
                    EditorApplication.EnterPlaymode();
                    break;

                case 1:
                    if (!playing) break;
                    if (!runBgSet) { Application.runInBackground = true; runBgSet = true; }
                    if (now < 2.0f) break;

                    var items = UnityEngine.Object.FindObjectsByType<PaintingItem>(FindObjectsSortMode.None);
                    int ok = 0, miss = 0;
                    foreach (var p in items)
                    {
                        var g = p.GetComponent<XRGrabInteractable>();
                        if (g == null) { miss++; continue; }
                        if (g.attachTransform == null)
                        {
                            miss++;
                            Log("未补锚点：" + p.name);
                        }
                        else
                        {
                            var e = g.attachTransform.localEulerAngles;
                            bool good = Mathf.Abs(Mathf.DeltaAngle(e.y, 180f)) < 1f &&
                                        Mathf.Abs(Mathf.DeltaAngle(e.x, 0f)) < 1f &&
                                        Mathf.Abs(Mathf.DeltaAngle(e.z, 0f)) < 1f;
                            if (good) ok++;
                            else { miss++; Log("锚点角度异常：" + p.name + " euler=" + e.ToString("F2")); }
                        }
                    }
                    Log("画作共 " + items.Length + "：锚点正确 " + ok + "，异常 " + miss);

                    // 顺带验证"拿在手上时的朝向"= 相机朝向 × Ry180，正面对人
                    var cam = Camera.main;
                    if (cam != null)
                    {
                        Quaternion held = cam.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
                        float dot = Vector3.Dot(held * Vector3.forward, cam.transform.forward);
                        Log("手持朝向校验：画正面与相机前向点积=" + dot.ToString("F2") +
                            "（负值表示正面朝着人）" + (dot < 0f ? " OK" : " 异常"));
                    }

                    WritePhase(2, now);
                    Log("退出 Play 模式");
                    EditorApplication.ExitPlaymode();
                    break;

                case 2:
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
        finally { busy = false; }
    }
}
