// CS423 便利店 —— 展品交互装配（机甲 + 死侍手办）
// 一次性脚本：给摆件配好「可拿起 · 可自由旋转 · 不可入包」
// marker: Assets/Store/.exhibit_interact_v1
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class ExhibitInteractBuild
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker    = "Assets/Store/.exhibit_interact_v5";
    const string Report    = @"D:\CS423期末项目资源\06_Preview\exhibit_interact.txt";

    static ExhibitInteractBuild() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += TryRun; return; }
        if (SceneManager.GetActiveScene().path != ScenePath) { EditorApplication.delayCall += TryRun; return; }

        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e)
        {
            File.WriteAllText(Report, "FAILED\n" + e);
            Debug.LogError("[EXHIBIT] 装配失败: " + e);
        }
    }

    [MenuItem("Tools/CS423/展品交互装配")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        Run();
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();

        var mech = GameObject.Find("PROP_Mech_Ornament");
        var dp   = GameObject.Find("PROP_Deadpool_Ornament");
        sb.AppendLine("mech found = " + (mech != null) + " , deadpool found = " + (dp != null));

        if (mech != null) Setup(mech, null, null, sb);
        if (dp != null)   Setup(dp, "死侍手办", "桌面摆件 · 1:7 模型 · 仅展示", sb);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        sb.AppendLine("场景已保存");
        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[EXHIBIT] 装配完成\n" + sb);
    }

    static void Setup(GameObject go, string title, string subtitle, StringBuilder sb)
    {
        sb.AppendLine("--- " + go.name + " ---");

        // 1) 包围盒
        var rends = go.GetComponentsInChildren<Renderer>();
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        Vector3 localCenter = go.transform.InverseTransformPoint(b.center);

        // 2) 碰撞体：用 mesh 的真实局部包围盒算（比渲染 bounds 准，不受父级旋转干扰），
        //    横向按世界尺寸补到至少 8cm，细长摆件才好被射线点中。
        Vector3 meshCenter, meshSize;
        if (!LocalAABB(go, out meshCenter, out meshSize))
        {
            meshCenter = localCenter;
            meshSize = go.transform.InverseTransformVector(b.size);
        }
        var box = go.GetComponent<BoxCollider>();
        if (box == null) box = go.AddComponent<BoxCollider>();
        Vector3 ls2 = go.transform.lossyScale;
        Vector3 finalSize = new Vector3(
            Mathf.Max(meshSize.x * 1.12f, 0.08f / Mathf.Max(Mathf.Abs(ls2.x), 0.0001f)),
            meshSize.y * 1.02f,
            Mathf.Max(meshSize.z * 1.12f, 0.08f / Mathf.Max(Mathf.Abs(ls2.z), 0.0001f)));
        box.center = meshCenter;
        box.size = finalSize;
        box.isTrigger = false;
        sb.AppendLine(string.Format("  mesh local size=({0:F3},{1:F3},{2:F3}) -> collider=({3:F3},{4:F3},{5:F3}) 世界≈({6:F3},{7:F3},{8:F3})",
            meshSize.x, meshSize.y, meshSize.z, finalSize.x, finalSize.y, finalSize.z,
            finalSize.x * ls2.x, finalSize.y * ls2.y, finalSize.z * ls2.z));

        // 3) 刚体：运动学（和机甲 / 口香糖同一套）
        var rb = go.GetComponent<Rigidbody>();
        if (rb == null) rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.mass = 0.4f;

        // 4) 抓取组件
        var grab = go.GetComponent<XRGrabInteractable>();
        if (grab == null) grab = go.AddComponent<XRGrabInteractable>();
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;
        grab.trackPosition = true;
        grab.trackRotation = true;
        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;

        // 4.5) 旋转层：把网格子物体收进 SpinRoot，转动时只转这一层
        var srT = go.transform.Find("SpinRoot");
        if (srT == null)
        {
            var srg = new GameObject("SpinRoot");
            srg.transform.SetParent(go.transform, false);
            srg.transform.localPosition = localCenter;
            srg.transform.localRotation = Quaternion.identity;
            srg.transform.localScale = Vector3.one;
            srT = srg.transform;
            sb.AppendLine("  新建 SpinRoot @ " + localCenter.ToString("F3"));
        }
        else
        {
            srT.localPosition = localCenter;
            srT.localRotation = Quaternion.identity;
            sb.AppendLine("  SpinRoot 已存在，原样归位");
        }

        // 无条件把散落的网格子物体收进 SpinRoot（之前运行过 Play 可能把层级弄乱）
        int moved = 0;
        var loose = new List<Transform>();
        foreach (Transform c in go.transform)
        {
            if (c == srT || c.name == "InspectPivot") continue;
            loose.Add(c);
        }
        foreach (var k in loose) { k.SetParent(srT, true); moved++; }
        // 若网格就在 go 自己身上（死侍这种单 mesh FBX 实例），把渲染组件挪到一个 Model 子物体里
        if (go.GetComponent<MeshFilter>() != null || go.GetComponent<MeshRenderer>() != null)
        {
            var model = new GameObject("Model");
            model.transform.SetParent(srT, false);
            model.transform.localPosition = -localCenter;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            var comps = new List<Component>();
            foreach (var comp in go.GetComponents<Component>())
            {
                if (comp is MeshFilter || comp is MeshRenderer) comps.Add(comp);
            }
            foreach (var comp in comps)
            {
                UnityEditorInternal.ComponentUtility.CopyComponent(comp);
                UnityEditorInternal.ComponentUtility.PasteComponentAsNew(model);
            }
            foreach (var comp in comps) Object.DestroyImmediate(comp);
            moved++;
            sb.AppendLine("  go 自带网格，已复制到 Model 子物体（" + comps.Count + " 个组件）");
        }

        sb.AppendLine("  收纳进 SpinRoot 的子物体 = " + moved + "，SpinRoot 现有子物体 = " + srT.childCount);
        foreach (Transform c in srT)
        {
            var r = c.GetComponent<Renderer>();
            if (r == null) r = c.GetComponentInChildren<Renderer>();
            sb.AppendLine("    · " + c.name + (r != null ? "  [Renderer OK]" : "  [无 Renderer]"));
        }

        // 5) 抓取枢轴（放在包围盒中心，转动时绕自身中心）
        var pivot = go.transform.Find("InspectPivot");
        if (pivot == null)
        {
            var p = new GameObject("InspectPivot");
            p.transform.SetParent(go.transform, false);
            pivot = p.transform;
        }
        pivot.localPosition = localCenter;
        pivot.localRotation = Quaternion.identity;
        grab.attachTransform = pivot;
        sb.AppendLine("  attachTransform = InspectPivot @ " + localCenter.ToString("F3"));

        // 6) 展示件标记（禁止入包 + 文案）
        var exh = go.GetComponent<MechInspectOnly>();
        if (exh == null) exh = go.AddComponent<MechInspectOnly>();
        if (!string.IsNullOrEmpty(title)) exh.title = title;
        if (!string.IsNullOrEmpty(subtitle)) exh.subtitle = subtitle;
        sb.AppendLine("  MechInspectOnly: " + exh.CardText.Replace("\n", " / "));

        // 7) 自由旋转
        var ins = go.GetComponent<ExhibitInspect>();
        if (ins == null) ins = go.AddComponent<ExhibitInspect>();
        sb.AppendLine("  ExhibitInspect = " + ins.enabled);

        go.layer = 0;
        sb.AppendLine("  grab.colliders = " + grab.colliders.Count);
    }

    // 精确局部包围盒：把每个 mesh 的 bounds 8 角点变换到 go 的局部空间
    static bool LocalAABB(GameObject go, out Vector3 center, out Vector3 size)
    {
        bool has = false;
        Vector3 mn = Vector3.zero, mx = Vector3.zero;
        Matrix4x4 g2l = go.transform.worldToLocalMatrix;

        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            Mesh m = null;
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null) m = mf.sharedMesh;
            if (m == null)
            {
                var smr = r as SkinnedMeshRenderer;
                if (smr != null) m = smr.sharedMesh;
            }
            if (m == null) continue;

            Matrix4x4 trs = g2l * r.transform.localToWorldMatrix;
            Bounds mb = m.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3(
                    (i & 1) == 0 ? -1f : 1f,
                    (i & 2) == 0 ? -1f : 1f,
                    (i & 4) == 0 ? -1f : 1f));
                Vector3 p = trs.MultiplyPoint3x4(c);
                if (!has) { mn = p; mx = p; has = true; }
                else { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
            }
        }

        center = has ? (mn + mx) * 0.5f : Vector3.zero;
        size = has ? (mx - mn) : Vector3.zero;
        return has;
    }
}



