// CS423 —— 出生点改到店门外（v3）
// v1：x=0.9 正对两扇门之间的中柱，射线打空；1.05 m 太贴脸。
// v2：横向扫描发现 B 扇只覆盖到 x≈0.77、A 扇从 x≈1.03 起，中间约 0.26 m 是门框中柱 —— 真的打不到。
//     但 v2 取"离门洞中心最近的可命中点"=0.75，正好压在 B 扇边缘（只剩 2 cm 余量），不稳。
// v3：出生点固定在 B 扇中部的 x=0.45（距边缘 0.33 m），z=-4.55（门外人行道上，距门 1.4 m）；
//     另出一张"退后 4 m 看店面"的参考图，方便对比开场视野。
// 菜单 Tools/CS423/重设出生点
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SpawnPointSetup
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_spawn";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const int W = 1600, H = 1000;
    const float Eye = 1.6f;
    const float DoorZ = -3.15f;
    const float SpawnX = 0.45f;    // B 扇（左扇）中部
    const float SpawnZ = -4.55f;   // 门外人行道，距门 1.4 m

    static double deadline;

    static SpawnPointSetup()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/重设出生点")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); File.WriteAllText(Marker, "v3"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 出生点失败: " + e); }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker)) { EditorApplication.update -= Poll; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v3"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 出生点出错: " + e); }
    }

    static void Run()
    {
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

        var scene = SceneManager.GetActiveScene();
        var rigs = Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include);
        if (rigs.Length == 0) { Debug.LogError("[CS423] 场景里没有 XROrigin"); return; }
        var rig = rigs[0].transform;

        // 脚下
        RaycastHit foot;
        bool hasFoot = Physics.Raycast(new Vector3(SpawnX, 1.0f, SpawnZ), Vector3.down, out foot, 3f, ~0);
        Debug.Log("[CS423] 出生点脚下: " + (hasFoot ? foot.collider.name + " 顶面y=" + (1.0f - foot.distance).ToString("F2") : "无地面"));

        // 摆 rig
        var spawn = new Vector3(SpawnX, 0f, SpawnZ);
        rig.position = spawn;
        rig.rotation = Quaternion.identity;
        Debug.Log("[CS423] 出生点 " + spawn.ToString("F2") + "，距门 " + Mathf.Abs(SpawnZ - DoorZ).ToString("F2") + " m");

        // 复核三个横坐标，确认没有踩在中柱上
        foreach (float x in new float[] { 0.45f, 0.90f, 1.35f })
        {
            RaycastHit h;
            bool hit = Physics.Raycast(new Vector3(x, Eye, SpawnZ), Vector3.forward, out h, 3f, ~0);
            Debug.Log("[CS423] 复核 x=" + x.ToString("F2") + " -> " + (hit ? h.collider.name + " d=" + h.distance.ToString("F2") : "空"));
        }

        // 实际出生视角
        Shoot("unity_spawn_01_出生视角.png",
              new Vector3(SpawnX, Eye, SpawnZ),
              new Vector3(SpawnX, 1.15f, DoorZ), 72f);

        // 参考：退到街上 4 m 看整间店面
        Shoot("unity_spawn_02_退后看店面.png",
              new Vector3(0.9f, Eye, -7.2f),
              new Vector3(0.9f, 1.5f, DoorZ), 60f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[CS423] 出生点设置完成");
    }

    static void Shoot(string file, Vector3 pos, Vector3 target, float vfov)
    {
        var go = new GameObject("ShotCam_Temp");
        SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(target);
        cam.fieldOfView = vfov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);
        cam.cullingMask = ~0;

        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;

        File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());

        Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
    }
}
