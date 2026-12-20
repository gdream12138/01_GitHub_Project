// CS423 —— 冷柜门"打不开"诊断
// 从店内正对冷柜的机位发物理射线，看射线到底先打到谁，以及门扇上各组件的状态
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class DiagFridge
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.vr_fridge_diag";
    static double deadline;

    static DiagFridge()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 300.0;
        EditorApplication.update += Poll;
    }

    [MenuItem("Tools/CS423/冷柜门诊断")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        Run();
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup > deadline || File.Exists(Marker))
        {
            EditorApplication.update -= Poll;
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        EditorApplication.update -= Poll;
        try { Run(); File.WriteAllText(Marker, "v1"); }
        catch (System.Exception e) { Debug.LogError("[CS423] 冷柜诊断出错: " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[CS423] ===== 冷柜门诊断 v2 =====");

        var root = GameObject.Find("Store_EnvProps_Set");
        sb.AppendLine("[CS423] envprops 根 = " + (root != null ? root.name : "找不到") + " active=" + (root != null && root.activeInHierarchy));

        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!t.name.StartsWith("SM_FridgeDoor")) continue;
            sb.AppendLine("[CS423] " + t.name + " pos=" + t.position.ToString("F2")
                          + " layer=" + t.gameObject.layer + "(" + LayerMask.LayerToName(t.gameObject.layer) + ")");
            foreach (var c in t.GetComponents<Component>())
                sb.AppendLine("        comp: " + c.GetType().Name);
            var col = t.GetComponent<Collider>();
            if (col != null)
                sb.AppendLine("        collider bounds=" + col.bounds.ToString("F3")
                              + " trigger=" + col.isTrigger + " enabled=" + col.enabled);
            var xi = t.GetComponent<XRSimpleInteractable>();
            if (xi != null)
                sb.AppendLine("        interactable enabled=" + xi.enabled
                              + " layers=" + xi.interactionLayers.value
                              + " colliders=" + xi.colliders.Count);
            else
                sb.AppendLine("        ✗ 没有 XRSimpleInteractable");
        }

        // 从店内朝冷柜打射线
        Vector3[] origins = {
            new Vector3(0.90f, 1.20f, 0.60f),
            new Vector3(0.90f, 1.20f, 1.60f),
            new Vector3(2.20f, 1.20f, 1.60f),
        };
        foreach (var o in origins)
        {
            Vector3 dir = new Vector3(0f, 0f, 1f);
            foreach (int mask in new int[] { ~(1 << 11), ~0 })
            {
                string maskName = mask == ~0 ? "全部层" : "排除Solid";
                var hits = Physics.RaycastAll(o, dir, 6f, mask, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                sb.AppendLine("[CS423] 射线 " + o.ToString("F2") + " 掩码=" + maskName + " 命中 " + hits.Length + " 个:");
                int shown = 0;
                foreach (var h in hits)
                {
                    sb.AppendLine("        " + h.distance.ToString("F3") + " m -> " + h.collider.name
                                  + " [" + LayerMask.LayerToName(h.collider.gameObject.layer) + "]");
                    if (++shown >= 5) break;
                }
            }
        }

        sb.AppendLine("[CS423] ===== 诊断结束 =====");
        Debug.Log(sb.ToString());
    }
}
