using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

[InitializeOnLoad]
public static class DeadpoolPlace
{
    const string MarkerPath = "Assets/Store/.deadpool_place_v4";
    const string FbxPath    = "Assets/Store/Models/Deadpool/Deadpool_Prop.fbx";
    const string ScenePath  = "Assets/Store/Scenes/Store.unity";
    const string ObjName    = "PROP_Deadpool_Ornament";

    // 目标：与机甲同一摆件量级（机甲高 0.24m），站在机甲左侧靠内
    const float TargetHeight = 0.24f;
    static readonly Vector3 TargetXZ = new Vector3(-2.780f, 0f, -0.990f);
    const float TableTopY = 0.95f;
    const float Yaw = 90f;   // 先试 +90，让正面朝顾客侧(+X)

    static DeadpoolPlace() { EditorApplication.delayCall += Run; }

    static void Run()
    {
        if (File.Exists(MarkerPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Run; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Run; return; }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== DeadpoolPlace v3 ===");
        sb.AppendLine("activeScene = " + EditorSceneManager.GetActiveScene().path);

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null)
        {
            sb.AppendLine("FBX NOT READY: " + FbxPath);
            Write(sb); return;
        }

        // 确保在 Store 场景
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 清旧
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == ObjName) Object.DestroyImmediate(t.gameObject);
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        go.name = ObjName;
        go.transform.SetParent(null);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, Yaw, 0f));
        go.transform.localScale = Vector3.one;

        Bounds b = CalcBounds(go);
        sb.AppendLine(string.Format("raw bounds size = {0:F4} {1:F4} {2:F4}", b.size.x, b.size.y, b.size.z));

        float s = TargetHeight / Mathf.Max(b.size.y, 0.0001f);
        go.transform.localScale = new Vector3(s, s, s);

        b = CalcBounds(go);
        sb.AppendLine(string.Format("scaled size = {0:F4} {1:F4} {2:F4}  scale={3:F5}", b.size.x, b.size.y, b.size.z, s));
        sb.AppendLine(string.Format("scaled bounds min={0} max={1}", b.min.ToString("F3"), b.max.ToString("F3")));

        Vector3 delta = new Vector3(
            TargetXZ.x - b.center.x,
            TableTopY  - b.min.y,
            TargetXZ.z - b.center.z);
        go.transform.position += delta;

        b = CalcBounds(go);
        sb.AppendLine(string.Format("final bounds min={0} max={1}", b.min.ToString("F3"), b.max.ToString("F3")));

        var bc = go.GetComponent<BoxCollider>();
        if (bc == null) bc = go.AddComponent<BoxCollider>();
        // collider 用本地空间盒
        Vector3 ls = go.transform.lossyScale;
        Vector3 localSize = new Vector3(b.size.x / ls.x, b.size.y / ls.y, b.size.z / ls.z);
        Vector3 localCenter = go.transform.InverseTransformPoint(b.center);
        bc.size = localSize;
        bc.center = localCenter;
        bc.isTrigger = false;

        var rs = go.GetComponentsInChildren<Renderer>();
        sb.AppendLine("renderers = " + rs.Length);
        foreach (var r in rs)
        {
            var m = r.sharedMaterial;
            sb.AppendLine("  renderer " + r.name + " mat=" + (m ? m.name : "NULL") + " shader=" + (m && m.shader ? m.shader.name : "-"));
            break;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        // 场景视口对准
        var sv = SceneView.lastActiveSceneView;
        if (sv != null)
        {
            sv.pivot = new Vector3(-2.70f, 1.07f, -0.80f);
            sv.size = 0.55f;
            sv.rotation = Quaternion.Euler(18f, 90f, 0f);
            sv.Repaint();
        }

        File.WriteAllText(MarkerPath, "done");
        sb.AppendLine("DONE");
        Write(sb);
    }

    static Bounds CalcBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        bool has = false;
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in rs)
        {
            if (r is MeshRenderer == false && r is SkinnedMeshRenderer == false) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static void Write(System.Text.StringBuilder sb)
    {
        string p = Path.Combine(Directory.GetCurrentDirectory(), "06_Preview_tmp_deadpool_place.txt");
        File.WriteAllText(p, sb.ToString());
        File.Copy(p, @"D:\CS423期末项目资源\06_Preview\deadpool_place.txt", true);
        Debug.Log(sb.ToString());
    }
}