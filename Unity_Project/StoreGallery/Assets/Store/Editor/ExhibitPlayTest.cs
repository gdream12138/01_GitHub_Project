// CS423 便利店 —— 展品交互 Play 实测（机甲 / 死侍手办）
// 验证：抓起事件链路、卡片弹出、旋转生效、不能入背包、松手复位
// marker: Assets/Store/.exhibit_playtest_v3
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class ExhibitPlayTest
{
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.exhibit_playtest_v3";

    static readonly List<string> log = new List<string>();
    static int step = -1;
    static float stepAt;
    static bool booted;
    static double bootAt;

    static GrabInteractionHandler handler;
    static GameObject mech, dp;
    static XRGrabInteractable mechGrab, dpGrab;
    static ExhibitInspect mechIns, dpIns;
    static Vector3 dpHomePos;

    static ExhibitPlayTest()
    {
        if (File.Exists(Marker)) return;
        bootAt = EditorApplication.timeSinceStartup;
        EditorApplication.delayCall += Boot;
    }

    static void Boot()
    {
        if (booted) return;
        if (EditorApplication.isPlaying)
        {
            EditorApplication.ExitPlaymode();
            EditorApplication.delayCall += Boot;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Boot; return; }
        if (EditorApplication.timeSinceStartup - bootAt < 5.0) { EditorApplication.delayCall += Boot; return; }
        EditorSceneManager.OpenScene(ScenePath);
        booted = true;
        EditorApplication.isPlaying = true;
        EditorApplication.update += Tick;
    }

    static void Log(string s) { log.Add(s); Debug.Log("[EXHIBIT-TEST] " + s); }
    static void Next() { step++; stepAt = Time.realtimeSinceStartup; }
    static float El => Time.realtimeSinceStartup - stepAt;

    static void Shot(string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__ExCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 200f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderType = CameraRenderType.Base;

        int W = 1100, H = 780;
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

    static void Finish()
    {
        EditorApplication.update -= Tick;
        File.WriteAllText(Path.Combine(Dir, "exhibit_playtest.txt"), string.Join("\n", log));
        File.WriteAllText(Marker, "v3");
        EditorApplication.isPlaying = false;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;

        if (handler == null)
        {
            handler = UnityEngine.Object.FindAnyObjectByType<GrabInteractionHandler>();
            if (handler == null) return;
            Application.runInBackground = true;

            dp = GameObject.Find("PROP_Deadpool_Ornament");
            mech = GameObject.Find("PROP_Mech_Ornament");
            dpGrab = dp != null ? dp.GetComponent<XRGrabInteractable>() : null;
            mechGrab = mech != null ? mech.GetComponent<XRGrabInteractable>() : null;
            dpIns = dp != null ? dp.GetComponent<ExhibitInspect>() : null;
            mechIns = mech != null ? mech.GetComponent<ExhibitInspect>() : null;
            if (dp != null) dpHomePos = dp.transform.position;

            Log("handler=" + (handler != null) + " dp=" + (dp != null) + " mech=" + (mech != null));
            Log("dpGrab=" + (dpGrab != null) + " dpIns=" + (dpIns != null) + " mechGrab=" + (mechGrab != null) + " mechIns=" + (mechIns != null));

            var dpsr = dp != null ? dp.transform.Find("SpinRoot") : null;
            var msr = mech != null ? mech.transform.Find("SpinRoot") : null;
            Log("dp SpinRoot=" + (dpsr != null) + " 子物体=" + (dpsr != null ? dpsr.childCount : 0));
            Log("mech SpinRoot=" + (msr != null) + " 子物体=" + (msr != null ? msr.childCount : 0));
            Next();
            return;
        }

        switch (step)
        {
            case 0:
                if (El < 1.0f) break;
                dpGrab.selectEntered.Invoke(new SelectEnterEventArgs());
                Log("模拟抓起死侍 -> handler.IsHolding=" + handler.IsHolding + " dpIns.IsHeld=" + (dpIns != null && dpIns.IsHeld));
                Next();
                break;

            case 1:
                if (El < 0.5f) break;
                {
                    var card = GameObject.Find("InspectCard");
                    Log("InspectCard 显示=" + (card != null && card.activeInHierarchy));
                    Next();
                }
                break;

            case 2:
                {
                    var sr = dp.transform.Find("SpinRoot");
                    Quaternion before = sr != null ? sr.rotation : Quaternion.identity;
                    var rend = dp.GetComponentInChildren<Renderer>();
                    Vector3 aabb0 = rend != null ? rend.bounds.size : Vector3.zero;
                    if (dpIns != null) dpIns.SpinBy(60f, 0f);
                    Quaternion after = sr != null ? sr.rotation : Quaternion.identity;
                    Vector3 aabb1 = rend != null ? rend.bounds.size : Vector3.zero;
                    Log("死侍 SpinBy(60) -> SpinRoot 世界旋转差 = " + Quaternion.Angle(before, after).ToString("F2") + "°（期望≈60）");
                    Log("  网格实际 AABB: " + aabb0.ToString("F3") + " -> " + aabb1.ToString("F3") + "（若不等说明网格真的跟着转了）");
                    Log("  SpinRoot 子物体数 = " + (sr != null ? sr.childCount : -1));
                    var p = dp.transform.position + new Vector3(0f, 0.12f, 0f);
                    Shot("exhibit_01_死侍旋转", p + new Vector3(0.30f, 0.06f, 0.30f), p, 40f);
                    Next();
                }
                break;

            case 3:
                if (El < 0.3f) break;
                {
                    bool ok = handler.PutHeldIntoBag();
                    Log("死侍 PutHeldIntoBag 返回=" + ok + "（期望 false）");
                    Next();
                }
                break;

            case 4:
                if (El < 0.3f) break;
                dpGrab.selectExited.Invoke(new SelectExitEventArgs());
                {
                    var sr = dp.transform.Find("SpinRoot");
                    bool reset = sr != null && Quaternion.Angle(sr.localRotation, Quaternion.identity) < 0.1f;
                    Log("模拟松手 -> handler.IsHolding=" + handler.IsHolding + " dpIns.IsHeld=" + (dpIns != null && dpIns.IsHeld) + " SpinRoot 复原=" + reset);
                }
                Next();
                break;

            case 5:
                if (El < 1.6f) break;
                Log("死侍归位后与原点距离 = " + Vector3.Distance(dp.transform.position, dpHomePos).ToString("F4") + " 米（期望 <0.02）");
                if (mechGrab != null) mechGrab.selectEntered.Invoke(new SelectEnterEventArgs());
                Log("模拟抓起机甲 -> handler.IsHolding=" + handler.IsHolding + " mechIns.IsHeld=" + (mechIns != null && mechIns.IsHeld));
                Next();
                break;

            case 6:
                if (El < 0.4f) break;
                {
                    var sr = mech.transform.Find("SpinRoot");
                    Quaternion before = sr != null ? sr.rotation : Quaternion.identity;
                    if (mechIns != null) mechIns.SpinBy(-75f, 15f);
                    Quaternion after = sr != null ? sr.rotation : Quaternion.identity;
                    Log("机甲 SpinBy(-75,15) -> SpinRoot 世界旋转差 = " + Quaternion.Angle(before, after).ToString("F2") + "°");
                    bool ok = handler.PutHeldIntoBag();
                    Log("机甲 PutHeldIntoBag 返回=" + ok + "（期望 false）");
                    var p = mech.transform.position + new Vector3(0f, 0.12f, 0f);
                    Shot("exhibit_02_机甲旋转", p + new Vector3(0.30f, 0.08f, 0.30f), p, 40f);
                    mechGrab.selectExited.Invoke(new SelectExitEventArgs());
                    Next();
                }
                break;

            case 7:
                if (El < 1.6f) break;
                Log("=== 测试结束 ===");
                Finish();
                break;
        }
    }
}

