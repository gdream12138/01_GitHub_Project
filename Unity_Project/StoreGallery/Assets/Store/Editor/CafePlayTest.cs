// 咖啡店交互链 Play 模式实测（一次性脚本）
// 点单 → 确认下单 → 结账扣钱 → 等两秒 → 取杯 → 坐下 → 空格喝一口 → 起身 → 走向门口
// 结果写 06_Preview/cafe_playtest.txt + 截图 playtest_xx.png
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor; // seq:516582
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CafePlayTest
{
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.cafe_play_test_v3";

    static readonly List<string> log = new List<string>();
    static int step = -1;
    static float t0;
    static float stepAt;
    static bool started;
    static CafeOrderSystem sys;

    static CafePlayTest()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.delayCall += Boot;
    }

    static void Boot()
    {
        if (EditorApplication.isPlaying)
        {
            EditorApplication.ExitPlaymode();
            EditorApplication.delayCall += Boot;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += Boot;
            return;
        }
        EditorSceneManager.OpenScene(ScenePath);
        started = true;
        EditorApplication.isPlaying = true;
        EditorApplication.update += Tick;
    }

    static object Call(string name, params object[] args)
    {
        if (sys == null) return null;
        var m = typeof(CafeOrderSystem).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (m == null) { log.Add("!! 找不到方法 " + name); return null; }
        return m.Invoke(sys, args);
    }

    static object Field(string name)
    {
        var f = typeof(CafeOrderSystem).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return f == null ? null : f.GetValue(sys);
    }

    static void Log(string s) { log.Add(s); Debug.Log("[TEST] " + s); }

    static void Shot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__TestCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 300f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderType = CameraRenderType.Base;

        int W = 1100, H = 720;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(go);
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
    }

    static void Next() { step++; stepAt = Time.realtimeSinceStartup; }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        var txt = string.Join("\n", log);
        File.WriteAllText(Path.Combine(Dir, "cafe_playtest.txt"), txt);
        File.WriteAllText(Marker, "v3");
        EditorApplication.isPlaying = false;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (sys == null)
        {
            sys = CafeOrderSystem.Instance;
            if (sys == null) return;
            Application.runInBackground = true;
            t0 = Time.realtimeSinceStartup;
            Next();
            Log("场景已启动 · 初始 余额 ¥" + sys.Wallet + " 状态 " + sys.State);
            return;
        }

        float dt = Time.realtimeSinceStartup - stepAt;

        switch (step)
        {
            case 0: // 选拿铁
                if (dt < 0.4f) return;
                Call("Pick", 1);
                Log("① 点菜单「拿铁」→ 已选 " + sys.Selected + " · 余额 ¥" + sys.Wallet);
                Shot("playtest_01_已选拿铁", new Vector3(-5.740f, 1.42f, 1.90f), new Vector3(-5.740f, 1.42f, 2.49f), 40f);
                Next();
                return;

            case 1: // 确认下单
                if (dt < 0.3f) return;
                Call("ConfirmOrder");
                Log("② 确认下单 → 状态 " + sys.State + " · 底部文案「" + sys.footer.text + "」");
                Shot("playtest_02_已下单", new Vector3(-5.740f, 1.42f, 1.90f), new Vector3(-5.740f, 1.42f, 2.49f), 40f);
                Next();
                return;

            case 2: // 结账
                if (dt < 0.3f) return;
                Call("Pay");
                Log("③ 结账 → 状态 " + sys.State + " · 余额 ¥" + sys.Wallet + "（应为 78）");
                Next();
                return;

            case 3: // 等制作：2 秒后杯子应自动出现在托盘上
                if (!(bool)Field("pickupReady"))
                {
                    if (dt > 15f)
                    {
                        Log("④ 超时：游戏时间没有推进（Unity 窗口失焦会暂停），Time.time=" + Time.time);
                        Finish();
                    }
                    return;
                }
                Log("④ 等 2 秒 → pickupReady=" + Field("pickupReady") +
                    " · 杯子自动出现在柜台 " + (sys.cup != null && sys.cup.activeSelf) +
                    " · 状态 " + sys.State + " · 底部「" + sys.footer.text + "」");
                Log("   diag: readyTime=" + Field("readyTime") + " Time.time=" + Time.time +
                    " enabled=" + sys.enabled + " active=" + sys.gameObject.activeInHierarchy +
                    " cupOnCounter=" + Field("cupOnCounter"));
                Shot("playtest_03a_自动出杯", new Vector3(-5.460f, 1.32f, 1.85f), new Vector3(-5.460f, 1.09f, 2.54f), 38f);
                Next();
                return;

            case 4: // 模拟抓起（真实操作是按 G）
                if (dt < 0.2f) return;
                sys.OnCupGrabbed();
                Log("⑤ 抓起杯子 → 状态 " + sys.State + " · 底部「" + sys.footer.text + "」");
                Shot("playtest_03_取杯", new Vector3(-5.460f, 1.30f, 1.90f), new Vector3(-5.460f, 1.10f, 2.54f), 38f);
                Next();
                return;

            case 5: // 坐下
                if (dt < 0.3f) return;
                Call("Sit", 0);
                var cam = Camera.main;
                Log("⑥ 坐下 A1 → 相机 " + (cam != null ? cam.transform.position.ToString("F3") : "null") +
                    " · 预期眼位 " + sys.seatEyes[0].position.ToString("F3"));
                Shot("playtest_04_坐姿", cam != null ? cam.transform.position : new Vector3(-6.05f, 1.15f, -0.85f),
                     cam != null ? cam.transform.position + cam.transform.forward : new Vector3(-6.05f, 1.15f, -3f), 60f);
                Next();
                return;

            case 6: // 喝一口
                if (dt < 0.3f) return;
                Call("Sip");
                var cup = sys.cup != null ? sys.cup.GetComponent<CafeCup>() : null;
                Log("⑦ 喝一口 → 状态 " + sys.State + " · 杯子空了 " + (cup != null && cup.IsEmpty));
                var c2 = Camera.main;
                Shot("playtest_05_喝完", c2 != null ? c2.transform.position : new Vector3(-6.05f, 1.15f, -0.85f),
                     c2 != null ? c2.transform.position + c2.transform.forward : new Vector3(-6.05f, 1.15f, -3f), 60f);
                Next();
                return;

            case 7: // 起身
                if (dt < 0.3f) return;
                Call("Stand");
                Log("⑧ 起身 → 状态 " + sys.State);
                Next();
                return;

            case 8: // 走到门口，检查感应门 + 告别文案
                if (dt < 0.3f) return;
                var c3 = Camera.main;
                var rig = c3 != null ? c3.transform.GetComponentInParent<CharacterController>() : null;
                var rp = rig != null ? rig.transform.position : Vector3.zero;
                if (rig != null) rig.transform.position = new Vector3(-7.15f, rp.y, -2.30f);
                Next();
                return;

            case 9:
                if (dt < 0.5f) return;
                Log("⑨ 门口 z<−3.30 触发了告别提示 = " + Field("leftOnce"));
                var leafL = GameObject.Find("SM_Cafe_DoorGlass_L");
                var leafR = GameObject.Find("SM_Cafe_DoorGlass_R");
                if (leafL != null) Log("   左门 y 旋转 " + leafL.transform.localEulerAngles.y.ToString("F1"));
                if (leafR != null) Log("   右门 y 旋转 " + leafR.transform.localEulerAngles.y.ToString("F1"));
                Shot("playtest_06_感应门", new Vector3(-7.15f, 1.50f, -1.60f), new Vector3(-7.15f, 1.30f, -4.20f), 65f);
                Next();
                return;

            case 10:
                if (dt < 0.3f) return;
                Log("⑩ 全链走完 · 最终 状态 " + sys.State + " · 余额 ¥" + sys.Wallet);
                Finish();
                return;
        }
    }
}
