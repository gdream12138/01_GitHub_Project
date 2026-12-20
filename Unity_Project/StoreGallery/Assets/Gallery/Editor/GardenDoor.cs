using UnityEditor;
using UnityEngine;

// 在一层入口圆厅西墙（出生点背后）开一道可开关的门，门外接一块草地花园。
// 由 DSHBridge 的 "garden" 命令或菜单 Tools/Build Garden Door 触发。
public static class GardenDoor
{
    const string RootName = "GardenDoor";
    const string MatDir = "Assets/Scenes/gallery/GeneratedMaterials";
    const float GND = -1.47f;
    const float FLOOR = -1.40f;
    const float DZ = 0.62f;
    const float W = 1.24f;
    const float H = 1.95f;
    static readonly Vector3 ROOM = new Vector3(-18.834f, 0f, 0.578f);

    static Material grassMat, stoneMat, trimMat, doorMat, plantMat, whiteMat, barkMat;

    [MenuItem("Tools/Build Garden Door")]
    public static void Build()
    {
        var old = GameObject.Find(RootName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var arch = GameObject.Find("Line004");
        if (arch != null) arch.SetActive(false);

        EnsureMats();
        var root = new GameObject(RootName).transform;

        float xOuter, xInner;
        if (!MeasureWall(out xOuter, out xInner))
        {
            Debug.LogError("GardenDoor: Building A 西墙测量失败");
            return;
        }
        float R = Mathf.Abs(ROOM.x - xOuter);
        float xDoor = ROOM.x - (R + 0.14f);

        CutWall(xOuter, xInner);
        BuildFacade(root, R);
        BuildFrame(root, xDoor);
        BuildLeaf(root, xDoor);
        BuildGarden(root, xDoor);
        Debug.Log("GardenDoor built xOuter=" + xOuter.ToString("F2") + " xInner=" + xInner.ToString("F2")
            + " xDoor=" + xDoor.ToString("F2") + " R=" + R.ToString("F2"));
    }

    // ---------- 材质 ----------
    static void EnsureMats()
    {
        System.IO.Directory.CreateDirectory(MatDir);
        grassMat = Lit("GardenGrass", new Color(0.31f, 0.46f, 0.24f), 0f, 0.12f);
        stoneMat = Lit("GardenStone", new Color(0.68f, 0.67f, 0.62f), 0f, 0.25f);
        trimMat = Lit("GardenTrim", new Color(0.08f, 0.10f, 0.12f), 0.15f, 0.35f);
        doorMat = Lit("GardenDoor", new Color(0.46f, 0.30f, 0.18f), 0.05f, 0.30f);
        plantMat = Lit("GardenPlant", new Color(0.22f, 0.40f, 0.24f), 0f, 0.15f);
        whiteMat = Lit("GardenWhite", new Color(0.88f, 0.88f, 0.85f), 0f, 0.2f);
        barkMat = Lit("GardenBark", new Color(0.26f, 0.20f, 0.15f), 0f, 0.1f);
    }

    static Material Lit(string name, Color c, float metallic, float smooth)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        m.SetColor("_Color", c);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- 测量西墙 ----------
    static bool MeasureWall(out float xOuter, out float xInner)
    {
        xOuter = ROOM.x - 3.4f;
        xInner = xOuter + 0.16f;
        var go = GameObject.Find("Building A");
        if (go == null) return false;
        var mf = go.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return false;
        var mesh = mf.sharedMesh;
        var tr = mf.transform;
        var verts = mesh.vertices;
        float mn = float.MaxValue, mx = float.MinValue;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 w = tr.TransformPoint(verts[i]);
            if (Mathf.Abs(w.z - DZ) > 0.70f) continue;
            if (w.y < FLOOR - 0.08f || w.y > 0.45f) continue;
            if (w.x < mn) mn = w.x;
        }
        if (mn == float.MaxValue) return false;
        // 只取西墙自身厚度（排除圆厅对面的墙）
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 w = tr.TransformPoint(verts[i]);
            if (Mathf.Abs(w.z - DZ) > 0.70f) continue;
            if (w.y < FLOOR - 0.08f || w.y > 0.45f) continue;
            if (w.x > mn + 1.20f) continue;
            if (w.x > mx) mx = w.x;
        }
        xOuter = mn;
        xInner = mx > mn ? mx : mn + 0.18f;
        return true;
    }

    // ---------- 裁掉墙上的门洞 ----------
    static void CutWall(float xOuter, float xInner)
    {
        var go = GameObject.Find("Building A");
        if (go == null) return;
        var mf = go.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;
        var rec = go.GetComponent<MeshCutRecord>();
        if (rec == null)
        {
            rec = go.AddComponent<MeshCutRecord>();
            rec.original = mf.sharedMesh;
        }
        if (rec.original == null || !rec.original.isReadable)
        {
            Debug.Log("GardenDoor: Building A 网格不可读，跳过裁切");
            return;
        }
        var mesh = UnityEngine.Object.Instantiate(rec.original);
        mesh.name = "BuildingA_DoorCut";
        var tr = mf.transform;
        float thick = Mathf.Clamp(xInner - xOuter, 0.16f, 0.80f);
        var box = new Bounds(new Vector3(xOuter + thick * 0.5f + 0.20f, FLOOR + H * 0.5f, DZ),
                             new Vector3(thick + 0.90f, H + 0.06f, W + 0.06f));
        var verts = mesh.vertices;
        int removed = 0;
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            int[] tris = mesh.GetTriangles(sub);
            var keep = new System.Collections.Generic.List<int>(tris.Length);
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                Vector3 a = tr.TransformPoint(verts[tris[i]]);
                Vector3 b = tr.TransformPoint(verts[tris[i + 1]]);
                Vector3 c = tr.TransformPoint(verts[tris[i + 2]]);
                Vector3 cen = (a + b + c) / 3f;
                Vector3 nrm = Vector3.Cross(b - a, c - a);
                bool wallLike = Mathf.Abs(nrm.normalized.y) < 0.5f;
                if (wallLike && box.Contains(cen)) { removed++; continue; }
                keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
            }
            mesh.SetTriangles(keep, sub);
        }
        string path = MatDir + "/BuildingA_DoorCut.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        mf.sharedMesh = mesh;
        rec.cut = mesh;
        Debug.Log("GardenDoor: 门洞裁切移除三角形 " + removed);
    }

    // ---------- 圆厅外立面（原模型只有内壁，外看会透视） ----------
    static void BuildFacade(Transform root, float R)
    {
        float rf = R + 0.14f;
        float top = 0.92f;
        float cy = (GND + top) * 0.5f;
        float h = top - GND;
        int made = 0;
        for (int a = -78; a <= 78; a += 8)
        {
            if (Mathf.Abs(a) < 14) continue;
            float th = a * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(-Mathf.Cos(th), 0f, Mathf.Sin(th));
            Vector3 pos = new Vector3(ROOM.x, cy, ROOM.z) + dir * rf;
            var t = Box("Facade_" + made, root, stoneMat, pos, new Vector3(0.52f, h, 0.20f));
            t.rotation = Quaternion.LookRotation(dir, Vector3.up);
            var cap = Box("FacadeCap_" + made, root, whiteMat, pos + Vector3.up * (top - cy + 0.07f), new Vector3(0.64f, 0.16f, 0.30f));
            cap.rotation = t.rotation;
            made++;
        }
    }

    // ---------- 门框 ----------
    static void BuildFrame(Transform root, float xDoor)
    {
        float half = W * 0.5f;
        Box("DoorPostN", root, stoneMat, new Vector3(xDoor + 0.14f, FLOOR + H * 0.5f, DZ + half + 0.10f), new Vector3(0.58f, H + 0.10f, 0.20f));
        Box("DoorPostS", root, stoneMat, new Vector3(xDoor + 0.14f, FLOOR + H * 0.5f, DZ - half - 0.10f), new Vector3(0.58f, H + 0.10f, 0.20f));
        Box("DoorLintel", root, stoneMat, new Vector3(xDoor + 0.14f, FLOOR + H + 0.10f, DZ), new Vector3(0.58f, 0.20f, W + 0.60f));
        Box("DoorSill", root, stoneMat, new Vector3(xDoor - 0.10f, FLOOR - 0.10f, DZ), new Vector3(0.95f, 0.12f, W + 0.10f));
        // 门洞内套：把裁切留下的锯齿边压在门套后面
        Box("DoorJambN", root, trimMat, new Vector3(xDoor + 0.20f, FLOOR + H * 0.5f, DZ + half - 0.06f), new Vector3(0.70f, H, 0.14f));
        Box("DoorJambS", root, trimMat, new Vector3(xDoor + 0.20f, FLOOR + H * 0.5f, DZ - half + 0.06f), new Vector3(0.70f, H, 0.14f));
        Box("DoorJambTop", root, trimMat, new Vector3(xDoor + 0.20f, FLOOR + H - 0.09f, DZ), new Vector3(0.70f, 0.18f, W + 0.30f));
        // 门洞内衬只遮盖裁切锯齿，不参与碰撞：否则会挡住角色胶囊，人走不出门
        foreach (var jn in new[] { "DoorJambN", "DoorJambS", "DoorJambTop" })
        {
            var jt = root.Find(jn);
            if (jt != null)
            {
                var jc = jt.GetComponent<Collider>();
                if (jc != null) jc.isTrigger = true;
            }
        }
    }

    // ---------- 门扇（铰链在北侧，向外开） ----------
    static void BuildLeaf(Transform root, float xDoor)
    {
        float half = W * 0.5f;
        var pivotGo = new GameObject("DoorPivot");
        pivotGo.transform.SetParent(root, false);
        pivotGo.transform.position = new Vector3(xDoor + 0.02f, FLOOR, DZ + half - 0.03f);

        float lw = W - 0.06f;
        float lh = H - 0.05f;
        var leaf = BoxLocal("DoorLeaf", pivotGo.transform, doorMat, new Vector3(0f, lh * 0.5f, -lw * 0.5f), new Vector3(0.07f, lh, lw));

        // 门板两侧的装饰线条
        BoxLocal("LeafTrimA", leaf, trimMat, new Vector3(0.040f, 0.32f, 0f), new Vector3(0.014f, 0.10f, lw - 0.18f));
        BoxLocal("LeafTrimB", leaf, trimMat, new Vector3(0.040f, -0.62f, 0f), new Vector3(0.014f, 0.10f, lw - 0.18f));
        // 把手（靠自由边一侧）
        BoxLocal("LeafHandle", leaf, trimMat, new Vector3(-0.09f, 0.02f, -lw * 0.5f + 0.14f), new Vector3(0.09f, 0.05f, 0.05f));

        var si = leaf.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
        si.enabled = true;

        var door = root.gameObject.AddComponent<SwingDoor>();
        door.pivot = pivotGo.transform;
        door.openAngle = 96f;
        door.speedDeg = 260f;
    }

    // ---------- 门外草地 ----------
    static void BuildGarden(Transform root, float xDoor)
    {
        // 草地本体（顶面 = GND）
        Box("Lawn", root, grassMat, new Vector3(xDoor - 3.95f, GND - 0.25f, DZ), new Vector3(8.0f, 0.50f, 9.0f));
        // 门口石阶
        Box("DoorApron", root, stoneMat, new Vector3(xDoor - 0.46f, GND - 0.09f, DZ), new Vector3(1.30f, 0.18f, W + 1.00f));
        // 石径
        Box("GardenPath", root, stoneMat, new Vector3(xDoor - 3.10f, GND - 0.09f, DZ), new Vector3(5.30f, 0.18f, 1.35f));

        // 矮墙（花园边）
        Box("GardenWallW", root, stoneMat, new Vector3(xDoor - 7.72f, GND + 0.28f, DZ), new Vector3(0.30f, 0.56f, 9.0f));
        Box("GardenWallN", root, stoneMat, new Vector3(xDoor - 3.95f, GND + 0.28f, DZ + 4.35f), new Vector3(8.0f, 0.56f, 0.30f));
        Box("GardenWallS", root, stoneMat, new Vector3(xDoor - 3.95f, GND + 0.28f, DZ - 4.35f), new Vector3(8.0f, 0.56f, 0.30f));
        Box("GardenCapW", root, whiteMat, new Vector3(xDoor - 7.72f, GND + 0.60f, DZ), new Vector3(0.42f, 0.10f, 9.1f));
        Box("GardenCapN", root, whiteMat, new Vector3(xDoor - 3.95f, GND + 0.60f, DZ + 4.35f), new Vector3(8.1f, 0.10f, 0.42f));
        Box("GardenCapS", root, whiteMat, new Vector3(xDoor - 3.95f, GND + 0.60f, DZ - 4.35f), new Vector3(8.1f, 0.10f, 0.42f));

        // 门两侧花坛
        Planter(root, new Vector3(xDoor - 0.95f, GND, DZ + 1.55f));
        Planter(root, new Vector3(xDoor - 0.95f, GND, DZ - 1.55f));

        // 树
        Tree(root, new Vector3(xDoor - 6.40f, GND, DZ + 2.90f), 1.0f);
        Tree(root, new Vector3(xDoor - 6.40f, GND, DZ - 2.90f), 1.0f);
        Tree(root, new Vector3(xDoor - 5.30f, GND, DZ - 6.30f), 0.85f);

        // 长椅
        Bench(root, new Vector3(xDoor - 3.20f, GND, DZ + 3.30f), 0f);
        Bench(root, new Vector3(xDoor - 3.20f, GND, DZ - 3.30f), 180f);

        // 灌木沿墙
        for (int i = 0; i < 5; i++)
        {
            float z = DZ - 3.60f + i * 1.80f;
            Bush("Hedge_" + i, root, new Vector3(xDoor - 7.20f, GND + 0.22f, z), new Vector3(0.85f, 0.55f, 0.85f));
        }

        AddLight(root, new Vector3(xDoor - 1.60f, GND + 2.60f, DZ + 1.40f));
        AddLight(root, new Vector3(xDoor - 5.20f, GND + 2.60f, DZ - 1.20f));
    }

    static void Planter(Transform root, Vector3 basePos)
    {
        Box("PlanterBox", root, stoneMat, basePos + Vector3.up * 0.32f, new Vector3(0.70f, 0.64f, 0.70f));
        Box("PlanterSoil", root, trimMat, basePos + Vector3.up * 0.65f, new Vector3(0.58f, 0.06f, 0.58f));
        Bush("PlanterBush", root, basePos + Vector3.up * 0.95f, new Vector3(0.62f, 0.52f, 0.62f));
    }

    static void Tree(Transform root, Vector3 basePos, float s)
    {
        for (int i = 0; i < 3; i++)
            Bush("TreeCrown" + i, root, basePos + Vector3.up * (1.55f + i * 0.42f) * s, new Vector3(1.5f - i * 0.30f, 1.10f, 1.5f - i * 0.30f) * s);
        var trunk = Box("TreeTrunk", root, barkMat, basePos + Vector3.up * 0.9f * s, new Vector3(0.28f, 1.9f, 0.28f) * s);
        trunk.name = "TreeTrunk";
    }

    static void Bench(Transform root, Vector3 basePos, float yaw)
    {
        var g = new GameObject("GardenBench").transform;
        g.SetParent(root, false);
        g.position = basePos;
        g.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box("BenchTop", g, doorMat, basePos + Vector3.up * 0.50f, new Vector3(1.90f, 0.10f, 0.60f));
        Box("BenchLegA", g, stoneMat, basePos + Vector3.up * 0.25f + g.right * 0.70f, new Vector3(0.16f, 0.50f, 0.50f));
        Box("BenchLegB", g, stoneMat, basePos + Vector3.up * 0.25f - g.right * 0.70f, new Vector3(0.16f, 0.50f, 0.50f));
    }

    // ---------- 基元 ----------
    static Transform Box(string name, Transform parent, Material mat, Vector3 center, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Transform BoxLocal(string name, Transform parent, Material mat, Vector3 localPos, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Transform Bush(string name, Transform parent, Vector3 center, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = plantMat;
        var col = go.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        return go.transform;
    }

    static void AddLight(Transform root, Vector3 pos)
    {
        var go = new GameObject("GardenLight");
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 16f;
        l.intensity = 2.2f;
        l.color = new Color(1f, 0.96f, 0.88f);
    }
}