using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// CS423 融合工程 —— 画作抓取朝向勘察（一次性）
// 目的：搞清画的正反面在本地坐标里是哪个轴，以及抓取时 XRI 怎么摆它
[InitializeOnLoad]
public static class GalleryPaintProbe
{
    const string GalleryScene = "Assets/Gallery/Scenes/SampleScene.unity";
    const string Marker = "Assets/Store/.gallery_paint_probe";
    const string Report = @"D:\CS423期末项目资源\06_Preview\gallery_paint_probe.txt";

    static readonly StringBuilder log = new StringBuilder();

    static GalleryPaintProbe()
    {
        if (File.Exists(Marker)) return;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.update -= Tick;
            EditorApplication.delayCall += () => EditorApplication.update += Tick;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.timeSinceStartup < 8.0) return;

        EditorApplication.update -= Tick;
        try { Run(); }
        catch (Exception e)
        {
            log.AppendLine("异常: " + e);
            File.WriteAllText(Report, log.ToString());
            Debug.LogError("[CS423] GalleryPaintProbe 失败: " + e);
        }
    }

    static void Run()
    {
        log.AppendLine("=== 画作抓取朝向勘察 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        EditorSceneManager.OpenScene(GalleryScene, OpenSceneMode.Single);

        var items = UnityEngine.Object.FindObjectsByType<PaintingItem>(FindObjectsInactive.Include);
        log.AppendLine("PaintingItem 共 " + items.Length + " 个");
        log.AppendLine("");

        int i = 0;
        foreach (var p in items)
        {
            i++;
            var t = p.transform;
            log.AppendLine("[" + i + "] " + p.name);
            log.AppendLine("    本地 pos=" + t.localPosition.ToString("F2") +
                           " euler=" + t.localEulerAngles.ToString("F1") +
                           " scale=" + t.localScale.ToString("F3"));
            log.AppendLine("    世界 pos=" + t.position.ToString("F2") +
                           " euler=" + t.eulerAngles.ToString("F1") +
                           " lossy=" + t.lossyScale.ToString("F3") +
                           " 父=" + (t.parent != null ? t.parent.name : "-"));

            // 子渲染体
            foreach (var r in p.GetComponentsInChildren<Renderer>(true))
            {
                var rt = r.transform;
                string mat = r.sharedMaterial != null ? r.sharedMaterial.name : "无材质";
                string shader = (r.sharedMaterial != null && r.sharedMaterial.shader != null)
                                ? r.sharedMaterial.shader.name : "?";
                log.AppendLine("      Renderer " + rt.name +
                               "  本地euler=" + rt.localEulerAngles.ToString("F1") +
                               " 本地scale=" + rt.localScale.ToString("F3") +
                               "  boundsSize=" + r.bounds.size.ToString("F2") +
                               "  材质=" + mat + " / " + shader);
            }

            var g = p.GetComponent<XRGrabInteractable>();
            if (g != null)
            {
                log.AppendLine("      Grab: attachTransform=" +
                               (g.attachTransform != null ? g.attachTransform.name : "null") +
                               "  trackRot=" + g.trackRotation +
                               " trackPos=" + g.trackPosition +
                               " throwOnDetach=" + g.throwOnDetach +
                               " useDynamicAttach=" + g.useDynamicAttach +
                               " farAttachMode=" + g.farAttachMode +
                               " movementType=" + g.movementType +
                               " 可动=" + g.enabled);
            }
            else log.AppendLine("      Grab: 无 XRGrabInteractable");

            // 是否有碰撞体
            var cols = p.GetComponentsInChildren<Collider>(true);
            log.AppendLine("      Collider 数=" + cols.Length +
                           (cols.Length > 0 ? (" 首个=" + cols[0].GetType().Name + " @" + cols[0].name) : ""));
            log.AppendLine("");
        }

        File.WriteAllText(Report, log.ToString());
        File.WriteAllText(Marker, DateTime.Now.ToString("s"));
        Debug.Log("[CS423] 画作朝向勘察完成");
    }
}
