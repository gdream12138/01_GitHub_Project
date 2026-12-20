// CS423 便利店 —— 机甲摆件可交互（拿起来看，不能入包，再按 G 放回台面）
// 一次性脚本：marker 存在则跳过；重复执行会先清掉旧组件再重建
// 菜单 Tools/CS423/机甲可交互
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class MechInteractBuild
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.mech_interact_v1";
    const string ObjName = "PROP_Mech_Ornament";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";
    const string Report = @"D:\CS423期末项目资源\06_Preview\mech_interact.txt";

    static MechInteractBuild() { EditorApplication.delayCall += TryRun; }

    [MenuItem("Tools/CS423/机甲可交互")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        try { Run(); } catch (System.Exception e) { Debug.LogError("[MECH] 可交互配置失败: " + e); }
    }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("[MECH] 当前不是 Store 场景"); return; }
        if (GameObject.Find(ObjName) == null) { Debug.LogWarning("[MECH] 场景里没有 " + ObjName); return; }

        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { File.WriteAllText(Report, "FAILED\n" + e); Debug.LogError("[MECH] 可交互配置失败: " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        var pivot = GameObject.Find(ObjName).transform;

        // 1) 世界 bounds -> pivot 本地
        var rends = pivot.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) throw new System.Exception("摆件下没有 renderer");
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        Vector3 localSize = pivot.InverseTransformVector(b.size);
        Vector3 localCenter = pivot.InverseTransformPoint(b.center);
        localSize = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
        sb.AppendLine(string.Format("世界 bounds size=({0:F3},{1:F3},{2:F3})  本地 size=({3:F3},{4:F3},{5:F3})",
            b.size.x, b.size.y, b.size.z, localSize.x, localSize.y, localSize.z));

        // 2) 碰撞体（略微放大便于瞄准）
        var box = pivot.GetComponent<BoxCollider>();
        if (box == null) box = pivot.gameObject.AddComponent<BoxCollider>();
        box.center = localCenter;
        box.size = new Vector3(Mathf.Max(localSize.x * 1.2f, 0.06f),
                               Mathf.Max(localSize.y * 1.12f, 0.10f),
                               Mathf.Max(localSize.z * 1.2f, 0.06f));
        sb.AppendLine(string.Format("碰撞体 center=({0:F3},{1:F3},{2:F3}) size=({3:F3},{4:F3},{5:F3})",
            box.center.x, box.center.y, box.center.z, box.size.x, box.size.y, box.size.z));

        // 3) 刚体：运动学，不参与物理模拟（跟口香糖同一套配置）
        var rb = pivot.GetComponent<Rigidbody>();
        if (rb == null) rb = pivot.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.mass = 0.4f;

        // 4) 抓取组件
        var grab = pivot.GetComponent<XRGrabInteractable>();
        if (grab == null) grab = pivot.gameObject.AddComponent<XRGrabInteractable>();
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;
        grab.trackPosition = true;
        grab.trackRotation = true;
        // 刚体是运动学的，必须用 Instantaneous 才会跟着手走（和口香糖/商品同一配置）
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;

        // 5) 展示件标记（禁止入包）
        var exh = pivot.GetComponent<MechInspectOnly>();
        if (exh == null) exh = pivot.gameObject.AddComponent<MechInspectOnly>();

        // 6) 层：Default，手柄射线、点按抓取都能打到
        pivot.gameObject.layer = 0;

        sb.AppendLine("XRGrabInteractable = " + (grab != null) + "，movementType = " + grab.movementType + "，colliders 绑定数 = " + grab.colliders.Count);
        sb.AppendLine("MechInspectOnly 文案 = " + exh.CardText.Replace("\n", " / "));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        sb.AppendLine("场景已保存");

        ShootCounter(sb);
        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[MECH] 可交互配置完成\n" + sb);
    }

    static void ShootCounter(StringBuilder sb)
    {
        var pivot = GameObject.Find(ObjName);
        if (pivot == null) return;
        Vector3 c = pivot.transform.position + Vector3.up * 0.12f;

        var go = new GameObject("ShotCam_Mech");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = c + new Vector3(1.05f, 0.32f, -0.85f);
        cam.transform.LookAt(c);
        cam.fieldOfView = 42f;
        cam.nearClipPlane = 0.02f;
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
        File.WriteAllBytes(Path.Combine(PreviewDir, "mech_interact_01_台面.png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
        sb.AppendLine("截图: mech_interact_01_台面.png");
    }
}
