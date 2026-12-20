// 一次性：导入咖啡店 FBX、整体偏移放置、禁用原右段街道墙、补缝墙，并输出 bounds 报告
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeImportBuild
{
    const string Marker = "Assets/Store/.cafe_import_v1";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Report = @"D:\CS423期末项目资源\06_Preview\cafe_import_report.txt";
    const string FbxDir = "Assets/Store/Models/Cafe";
    static readonly string[] Fbx = { "SM_Cafe_Shell", "SM_Cafe_Counter", "SM_Cafe_Equipment", "SM_Cafe_Furniture", "SM_Cafe_Decor" };
    const float OffsetX = -1.0f;

    static CafeImportBuild() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) { Debug.LogWarning("[CAFE-IMPORT] 非 Store 场景"); return; }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var sb = new StringBuilder();
        sb.AppendLine("== 导入咖啡店 v1 ==");

        var old = GameObject.Find("CAFE_Root");
        if (old != null) Object.DestroyImmediate(old);

        var rootGo = new GameObject("CAFE_Root");
        rootGo.transform.position = new Vector3(OffsetX, 0f, 0f);
        rootGo.transform.rotation = Quaternion.identity;
        rootGo.transform.localScale = Vector3.one;

        foreach (var n in Fbx)
        {
            var path = FbxDir + "/" + n + ".fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { sb.AppendLine("  [缺] " + path); continue; }
            var inst = PrefabUtility.InstantiatePrefab(asset, rootGo.transform) as GameObject;
            if (inst == null) { sb.AppendLine("  [实例化失败] " + path); continue; }
            sb.AppendLine($"  实例 {n}  pos={inst.transform.position} rot={inst.transform.eulerAngles} scale={inst.transform.localScale}");
        }

        // 禁用原街道右段墙（咖啡店自带替换段）
        var oldWall = GameObject.Find("Store_Street_Set/SM_Block_SelfWall_R");
        if (oldWall == null)
        {
            var t = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(x => x.name == "SM_Block_SelfWall_R");
            if (t != null) oldWall = t.gameObject;
        }
        if (oldWall != null) { oldWall.SetActive(false); sb.AppendLine("  已禁用原 SM_Block_SelfWall_R"); }
        else sb.AppendLine("  [警告] 未找到 SM_Block_SelfWall_R");

        // 补缝墙：便利店主立面与咖啡店左外墙之间的 1.0 m
        var seamOld = GameObject.Find("Store_Street_Set/SM_Block_SeamWall_Cafe");
        if (seamOld != null) Object.DestroyImmediate(seamOld);
        var seam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seam.name = "SM_Block_SeamWall_Cafe";
        var seamParent = GameObject.Find("Store_Street_Set");
        if (seamParent != null) seam.transform.SetParent(seamParent.transform, false);
        seam.transform.position = new Vector3(-4.5f, 1.8f, -3.125f);
        seam.transform.localScale = new Vector3(1.0f, 3.6f, 0.05f);
        var blockMat = AssetDatabase.FindAssets("M_Block_Wall t:Material")
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault();
        var mr = seam.GetComponent<Renderer>();
        if (blockMat != null) mr.sharedMaterial = blockMat;
        sb.AppendLine("  补缝墙材质 = " + (blockMat != null ? blockMat.name : "null") + "  renderer=" + (mr != null));

        // 报告
        var rends = rootGo.GetComponentsInChildren<Renderer>(true);
        sb.AppendLine($"\n  CAFE_Root 渲染器数 = {rends.Length}");
        if (rends.Length > 0)
        {
            var min = Vector3.one * float.MaxValue; var max = Vector3.one * float.MinValue;
            foreach (var r in rends) { min = Vector3.Min(min, r.bounds.min); max = Vector3.Max(max, r.bounds.max); }
            sb.AppendLine($"  总 bounds X {min.x:F2}..{max.x:F2}  Y {min.y:F2}..{max.y:F2}  Z {min.z:F2}..{max.z:F2}");
        }

        string[] probes = { "SM_Cafe_Floor", "SM_Cafe_Wall_Back", "SM_Cafe_FrontCounter", "SM_Cafe_BackCounter",
                            "SM_Cafe_SelfWall", "SM_SelfWall_Cafe_L_Pier1", "SM_SelfWall_Cafe_Lintel",
                            "SM_SelfWall_Cafe_R_Pier1", "SM_Cafe_TableTop_A", "SM_Cafe_Sign", "SM_Cafe_ChairSeat_A1" };
        sb.AppendLine("\n  关键件 bounds:");
        foreach (var p in probes)
        {
            var rs = rends.Where(r => r.name.StartsWith(p)).ToList();
            foreach (var r in rs)
            {
                var b = r.bounds;
                sb.AppendLine($"    {r.name,-30} X {b.min.x:F2}..{b.max.x:F2}  Y {b.min.y:F2}..{b.max.y:F2}  Z {b.min.z:F2}..{b.max.z:F2}  材质={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}");
            }
        }

        sb.AppendLine("\n  材质清单(FBX 自带):");
        foreach (var g in rends.Select(r => r.sharedMaterial != null ? r.sharedMaterial.name : "null").Distinct().OrderBy(x => x))
            sb.AppendLine("    " + g);

        sb.AppendLine("\n  AirWall 情况:");
        foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!tr.name.Contains("AirWall")) continue;
            var cols = tr.GetComponentsInChildren<Collider>(true).Select(c => c.GetType().Name + (c is BoxCollider bc ? $" size={bc.size} center={bc.center}" : ""));
            sb.AppendLine($"    {tr.name} active={tr.gameObject.activeInHierarchy} pos={tr.position}  colliders={string.Join(",", cols)}");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        File.WriteAllText(Report, sb.ToString());
        File.WriteAllText(Marker, "v1");
        Debug.Log("[CAFE-IMPORT] 完成，报告 " + Report);
    }
}
