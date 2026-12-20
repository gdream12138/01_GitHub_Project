// 一次性脚本：Play 模式实测机甲交互（点击拿起 / 再点放回 / 拒绝入包）
// 便利店 Rig 用的是 Near-Far Interactor（不是 XRRayInteractor），这里按它的选择方式驱动
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[InitializeOnLoad]
public static class MechPlayTest
{
    const string Marker = "Assets/Store/.mech_playtest_v1";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    static readonly string LogPath = Path.Combine(OutDir, "mech_playtest.txt");

    static int step;
    static double t0;
    static GameObject mech;
    static Vector3 homePos;
    static Quaternion homeRot;
    static NearFarInteractor nf;
    static GrabInteractionHandler handler;
    static int bagBefore = -1;
    static bool ran;
    static bool hoverOk;

    static MechPlayTest() { EditorApplication.playModeStateChanged += OnState; }

    static void OnState(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredPlayMode && !ran && !File.Exists(Marker))
        {
            ran = true;
            step = 0;
            t0 = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }
    }

    static void Log(string s) { File.AppendAllText(LogPath, s + "\n"); Debug.Log("[MECH-TEST] " + s); }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup - t0 < 3.0) return;

        if (step == 0)
        {
            if (File.Exists(LogPath)) File.Delete(LogPath);
            mech = GameObject.Find("PROP_Mech_Ornament");
            if (mech == null) { Log("FAIL: 找不到机甲"); Finish(); return; }
            homePos = mech.transform.position;
            homeRot = mech.transform.rotation;
            Log("机甲 XRGrabInteractable = " + (mech.GetComponent<XRGrabInteractable>() != null) +
                "，碰撞体 = " + (mech.GetComponent<BoxCollider>() != null));
            Log("机甲 home = " + homePos.ToString("F3"));

            handler = Object.FindAnyObjectByType<GrabInteractionHandler>();
            bagBefore = InventorySystem.Instance != null ? InventorySystem.Instance.Count : -1;
            Log("背包初始件数 = " + bagBefore);

            // 站到机甲前，右手对准机甲
            var cam = Camera.main;
            var nfs = Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Log("Near-Far Interactor 共 " + nfs.Length + " 个");
            foreach (var n in nfs) Log("  " + n.name + " @ " + n.transform.parent.name);
            nf = null;
            foreach (var n in nfs) if (n.transform.parent.name.Contains("Right")) { nf = n; break; }
            if (nf == null && nfs.Length > 0) nf = nfs[0];
            Log("使用交互器 = " + (nf != null ? nf.transform.parent.name + "/" + nf.name : "无"));

            if (cam != null && nf != null)
            {
                Vector3 target = mech.transform.position + Vector3.up * 0.12f;
                Vector3 stand = target + new Vector3(0.45f, 0.22f, -0.70f);
                var origin = cam.transform.root.GetComponentInChildren<Unity.XR.CoreUtils.XROrigin>(true);
                if (origin != null) origin.transform.position += stand - cam.transform.position;
                cam.transform.rotation = Quaternion.LookRotation((target - cam.transform.position).normalized, Vector3.up);
                var ctrl = nf.transform.parent;
                ctrl.rotation = Quaternion.LookRotation((target - ctrl.position).normalized, Vector3.up);
                Log("机位 " + cam.transform.position.ToString("F3") + "，手位 " + ctrl.position.ToString("F3"));
            }

            step = 1;
            t0 = EditorApplication.timeSinceStartup;
            return;
        }

        if (step == 1)
        {
            hoverOk = false;
            if (nf != null)
                foreach (var h in nf.interactablesHovered)
                    if (h is XRGrabInteractable g && g.gameObject == mech) hoverOk = true;
            Log("射线指到机甲（hover 命中）= " + hoverOk);
            if (nf == null) { Finish(); return; }

            // 模拟第一次点击：选中
            nf.StartManualInteraction((IXRSelectInteractable)mech.GetComponent<XRGrabInteractable>());
            Log("已触发第一次点击（拿起）");
            step = 2;
            t0 = EditorApplication.timeSinceStartup;
            return;
        }

        if (step == 2 && EditorApplication.timeSinceStartup - t0 > 1.0)
        {
            Log("拿起后：离原位 " + Vector3.Distance(mech.transform.position, homePos).ToString("F3") + " m，位置 " + mech.transform.position.ToString("F3"));
            Log("拿起后：卡片是否显示 = " + (GameObject.Find("InspectCard") != null && GameObject.Find("InspectCard").activeInHierarchy));
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mech_test_01_拿起.png"));
            step = 3;
            t0 = EditorApplication.timeSinceStartup;
            return;
        }

        if (step == 3 && EditorApplication.timeSinceStartup - t0 > 0.6)
        {
            bool ok = handler != null && handler.PutHeldIntoBag();
            int now = InventorySystem.Instance != null ? InventorySystem.Instance.Count : -1;
            Log("手持按 F 入包 -> " + (ok ? "成功了（错误！）" : "被拒绝（正确）") + "，背包件数 " + bagBefore + " -> " + now);
            step = 4;
            t0 = EditorApplication.timeSinceStartup;
            return;
        }

        if (step == 4 && EditorApplication.timeSinceStartup - t0 > 0.4)
        {
            if (nf.isPerformingManualInteraction) nf.EndManualInteraction();
            Log("已触发第二次点击（放回）");
            step = 5;
            t0 = EditorApplication.timeSinceStartup;
            return;
        }

        if (step == 5 && EditorApplication.timeSinceStartup - t0 > 2.2)
        {
            float d = Vector3.Distance(mech.transform.position, homePos);
            Log("放回后：离原位 " + d.ToString("F3") + " m");
            Log(d < 0.02f ? "结果：已回到台面原位（正确）" : "结果：没回原位（需修）");
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mech_test_02_放回.png"));
            step = 6;
            t0 = EditorApplication.timeSinceStartup;
            return;
        }

        if (step == 6 && EditorApplication.timeSinceStartup - t0 > 0.8)
        {
            Log("DONE");
            File.WriteAllText(Marker, "v1");
            Finish();
        }
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
    }
}
