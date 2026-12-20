using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// CS423 融合工程 —— 传送门端到端冒烟测试（一次性）
// 注意：编辑器失焦时 Play 模式会被节流到近乎静止（实测 16 s 墙钟只走 1.04 s 游戏时间），
// 所以所有等待都用“游戏时间 Time.time”，并且进 Play 后先打开 runInBackground。
// re-arm v3
[InitializeOnLoad]
public static class PortalSmokeTest
{
    const string StoreScene = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.portal_smoke";
    const string PhaseFile = "Assets/Store/.portal_smoke_phase";
    const string Report = @"D:\CS423期末项目资源\06_Preview\portal_smoke.txt";

    static bool busy;
    static bool runBgSet;

    static PortalSmokeTest()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.update += Tick;
    }

    static void Log(string s)
    {
        File.AppendAllText(Report, s + Environment.NewLine);
        Debug.Log("[CS423][smoke] " + s);
    }

    // 阶段文件格式： phase;wallTime;gameTime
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
                    File.WriteAllText(Report, "=== 传送门冒烟测试 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===\n");
                    EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);
                    WritePhase(1, 0f);
                    Log("阶段1 打开 Store，进入 Play 模式");
                    EditorApplication.EnterPlaymode();
                    break;

                case 1:
                    if (!playing) break;
                    if (!runBgSet) { Application.runInBackground = true; runBgSet = true; }
                    if (now < 2.5f) break;
                    WalkInto("store", new Vector3(3.40f, 0.02f, -11.40f), new Vector3(0f, 0f, -0.06f), 15);
                    WritePhase(2, now);
                    Log("阶段2 从人行道朝门推进，当前场景 " + SceneManager.GetActiveScene().name);
                    break;

                case 2:
                    if (!playing) break;
                    if (!runBgSet) { Application.runInBackground = true; runBgSet = true; }
                    if (now - g0 < 4.0f) break;
                    Verify("Store → SampleScene", "SampleScene", new Vector3(-20.60f, -1.44f, 0.62f));
                    WalkInto("gallery", new Vector3(-20.60f, -1.42f, 0.62f), new Vector3(-0.06f, 0f, 0f), 20);
                    WritePhase(3, now);
                    Log("阶段3 从画廊朝门外推进，当前场景 " + SceneManager.GetActiveScene().name);
                    break;

                case 3:
                    if (!playing) break;
                    if (!runBgSet) { Application.runInBackground = true; runBgSet = true; }
                    if (now - g0 < 4.0f) break;
                    Verify("SampleScene → Store", "Store", new Vector3(3.40f, 0.05f, -11.55f));
                    WritePhase(4, now);
                    Log("阶段4 校验完成");
                    break;

                case 4:
                    if (playing) { WritePhase(5, now); Log("阶段5 退出 Play 模式"); EditorApplication.ExitPlaymode(); break; }
                    WritePhase(5, now);
                    break;

                case 5:
                    if (playing) break;
                    File.WriteAllText(Marker, DateTime.Now.ToString("s"));
                    File.Delete(PhaseFile);
                    EditorApplication.update -= Tick;
                    Log("=== 测试结束 ===");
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

    static void WalkInto(string tag, Vector3 start, Vector3 step, int steps)
    {
        var rig = GameObject.Find("XR Origin (XR Rig)");
        if (rig == null) { Log(tag + "：找不到 rig"); return; }

        var cc = rig.GetComponent<CharacterController>();
        if (cc == null) cc = rig.GetComponentInChildren<CharacterController>();

        if (cc != null) cc.enabled = false;
        rig.transform.position = start;
        if (cc != null) cc.enabled = true;

        if (cc != null)
            for (int i = 0; i < steps; i++) cc.Move(step);

        Log(tag + "：起点 " + start.ToString("F2") + " → 推进后 " + rig.transform.position.ToString("F2") +
            " 游戏时间 " + Time.time.ToString("F1"));
    }

    static void Verify(string label, string expectScene, Vector3 expectPos)
    {
        var active = SceneManager.GetActiveScene().name;
        var rig = GameObject.Find("XR Origin (XR Rig)");
        Vector3 pos = rig != null ? rig.transform.position : new Vector3(9999, 9999, 9999);
        float err = Vector3.Distance(pos, expectPos);
        bool okScene = active == expectScene;
        bool okPos = rig != null && err < 0.8f;
        Log(label + " 场景=" + active + "（期望 " + expectScene + "）" + (okScene ? " OK" : " 失败"));
        Log("        rig=" + pos.ToString("F2") + "（期望 " + expectPos.ToString("F2") + "）误差 " +
            err.ToString("F2") + "m " + (okPos ? "OK" : "失败"));
    }
}
