using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// 画廊扩建：二层大厅 + 楼梯桥 + 露台。所有构件用基本体拼装，风格与既有画廊一致。
public static class GalleryWing
{
    public class Spot
    {
        public string title, artist, texPath;
        public Vector3 pos, normal;
    }

    public static readonly List<Spot> Spots = new List<Spot>();

    public const string RootName = "GalleryExpansion";
    public const string MatDir = "Assets/Scenes/gallery/GeneratedMaterials";
    public const string TexDir = "Assets/Scenes/gallery/textures";

    public const float GY = -1.40f;   // 原有画廊地面
    public const float FLY = 1.55f;   // 二层地面
    public const float SLAB = 0.30f;  // 楼板厚
    public const float ROOF = 5.40f;  // 大厅屋顶下皮

    const float HX0 = 4.60f, HX1 = 17.40f, HZ0 = -7.60f, HZ1 = 7.80f, T = 0.40f;

    static Material wallMat, trimMat, whiteMat, woodMat, stoneMat, plantMat;

    [MenuItem("Tools/Build Gallery Wing")]
    public static void Build()
    {
        var old = GameObject.Find(RootName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        Spots.Clear();
        EnsureMats();
        var root = new GameObject(RootName).transform;
        EnsureReadable();
        BuildOutdoorStair(root);
        BuildPlaza(root);
        BuildBalcony(root);
        CutDoorOpening();
        BuildDoorFrame(root);
        BuildKeyboardWalk();
        BuildHall(root);
        BuildTerrace(root);
        FillSpots();
        Debug.Log("GalleryWing built spots=" + Spots.Count);
    }

    static void EnsureMats()
    {
        Directory.CreateDirectory(MatDir);
        wallMat = Lit("WingWall", new Color(0.56f, 0.62f, 0.66f), 0f, 0.15f);
        trimMat = Lit("WingTrim", new Color(0.05f, 0.07f, 0.10f), 0.1f, 0.35f);
        whiteMat = Lit("WingWhite", new Color(0.86f, 0.86f, 0.84f), 0f, 0.2f);
        stoneMat = Lit("WingStone", new Color(0.66f, 0.65f, 0.61f), 0f, 0.3f);
        plantMat = Lit("WingPlant", new Color(0.24f, 0.42f, 0.25f), 0f, 0.2f);
        woodMat = Wood();
    }

    // ---------- 楼梯 ----------
    static void BuildStair(Transform root)
    {
        float x0 = -2.40f, x1 = 1.42f, z0 = 1.20f, z1 = 2.80f;
        int n = 20;
        float rise = (FLY - GY) / n;
        float run = (x1 - x0) / n;
        for (int i = 0; i < n; i++)
        {
            float cx = x0 + run * (i + 0.5f);
            float top = GY + rise * (i + 1);
            float h = top - GY;
            Box("Step_" + i, root, stoneMat, new Vector3(cx, GY + h * 0.5f, (z0 + z1) * 0.5f), new Vector3(run, h, z1 - z0));
        }
        // 斜向梯帮（两侧）
        float dx = x1 - x0, dy = FLY - GY;
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
        foreach (float zz in new float[] { z0 - 0.08f, z1 + 0.08f })
        {
            var t = Box("StairStringer", root, whiteMat, new Vector3((x0 + x1) * 0.5f, (GY + FLY) * 0.5f + 0.55f, zz), new Vector3(len, 1.10f, 0.16f));
            t.rotation = Quaternion.Euler(0f, 0f, ang);
        }
    }

    // ---------- 楼梯到大厅的连接桥 ----------
    static void BuildBridge(Transform root)
    {
        float bx0 = 1.60f, bx1 = HX0 + 0.20f;
        float bz0 = 1.00f, bz1 = 3.00f;
        float cx = (bx0 + bx1) * 0.5f, cz = (bz0 + bz1) * 0.5f;
        float w = bx1 - bx0, d = bz1 - bz0;
        Box("BridgeSlab", root, whiteMat, new Vector3(cx, FLY - SLAB * 0.5f, cz), new Vector3(w, SLAB, d));
        FloorPanel("BridgeFloor", root, woodMat, new Vector3(cx, FLY + 0.004f, cz), w, d, 0.55f);
        Box("BridgeWallS", root, wallMat, new Vector3(cx, (0.75f + 4.20f) * 0.5f, bz0 - 0.12f), new Vector3(w, 4.20f - 0.75f, 0.24f));
        Box("BridgeWallN", root, wallMat, new Vector3(cx, (0.75f + 4.20f) * 0.5f, bz1 + 0.12f), new Vector3(w, 4.20f - 0.75f, 0.24f));
        Box("BridgeRoof", root, whiteMat, new Vector3(cx, 4.35f, cz), new Vector3(w + 0.2f, 0.30f, d + 0.6f));

        // 西端门洞（楼梯从这里上来）
        float px = bx0 - 0.12f;
        float oz0 = 1.15f, oz1 = 2.85f, otop = FLY + 2.45f;
        Box("PortalS", root, wallMat, new Vector3(px, (0.75f + 4.20f) * 0.5f, (bz0 - 0.12f + oz0) * 0.5f), new Vector3(0.24f, 4.20f - 0.75f, oz0 - (bz0 - 0.24f)));
        Box("PortalN", root, wallMat, new Vector3(px, (0.75f + 4.20f) * 0.5f, (oz1 + bz1 + 0.12f) * 0.5f), new Vector3(0.24f, 4.20f - 0.75f, bz1 + 0.24f - oz1));
        Box("PortalHeader", root, wallMat, new Vector3(px, (otop + 4.20f) * 0.5f, cz), new Vector3(0.24f, 4.20f - otop, oz1 - oz0));
        Box("PortalSill", root, wallMat, new Vector3(px, (0.75f + FLY) * 0.5f, cz), new Vector3(0.24f, FLY - 0.75f, oz1 - oz0));
        Box("PortalTrim", root, trimMat, new Vector3(px - 0.16f, otop + 0.06f, cz), new Vector3(0.12f, 0.12f, oz1 - oz0 + 0.24f));
    }

    // ---------- 二层大厅 ----------
    static void BuildHall(Transform root)
    {
        float cx = (HX0 + HX1) * 0.5f;
        float cz = (HZ0 + HZ1) * 0.5f;
        float w = HX1 - HX0;
        float d = HZ1 - HZ0;

        Box("HallSlab", root, whiteMat, new Vector3(cx, FLY - SLAB * 0.5f, cz), new Vector3(w + T * 2f, SLAB, d + T * 2f));
        FloorPanel("HallFloor", root, woodMat, new Vector3(cx, FLY + 0.004f, cz), w, d, 0.55f);

        float wb = FLY - SLAB;
        float wh = ROOF - wb;
        float my = (ROOF + wb) * 0.5f;

        // 南墙：室外楼梯入口门洞 x DOOR_X0..DOOR_X1
        float dz0 = DOOR_X0, dz1 = DOOR_X1;
        Box("WallSL", root, wallMat, new Vector3((HX0 - T + dz0) * 0.5f, my, HZ0 - T * 0.5f), new Vector3(dz0 - (HX0 - T), wh, T));
        Box("WallSR", root, wallMat, new Vector3((dz1 + HX1 + T) * 0.5f, my, HZ0 - T * 0.5f), new Vector3(HX1 + T - dz1, wh, T));
        float sLH = ROOF - DoorTop;
        Box("WallSLintel", root, wallMat, new Vector3((dz0 + dz1) * 0.5f, ROOF - sLH * 0.5f, HZ0 - T * 0.5f), new Vector3(dz1 - dz0, sLH, T));
        Box("WallE", root, wallMat, new Vector3(HX1 + T * 0.5f, my, cz), new Vector3(T, wh, d));

        // 北墙：通往露台的门洞 x 10.2..12.2
        float nz0 = 10.20f, nz1 = 12.20f;
        Box("WallNL", root, wallMat, new Vector3((HX0 - T + nz0) * 0.5f, my, HZ1 + T * 0.5f), new Vector3(nz0 - (HX0 - T), wh, T));
        Box("WallNR", root, wallMat, new Vector3((nz1 + HX1 + T) * 0.5f, my, HZ1 + T * 0.5f), new Vector3(HX1 + T - nz1, wh, T));
        float nLH = ROOF - (FLY + 2.30f);
        Box("WallNLintel", root, wallMat, new Vector3((nz0 + nz1) * 0.5f, ROOF - nLH * 0.5f, HZ1 + T * 0.5f), new Vector3(nz1 - nz0, nLH, T));

        // 西墙：连接桥洞口 z 1.0..3.0
        float oz0 = 1.00f, oz1 = 3.00f;
        Box("WallWS", root, wallMat, new Vector3(HX0 - T * 0.5f, my, (HZ0 - T + oz0) * 0.5f), new Vector3(T, wh, oz0 - (HZ0 - T)));
        Box("WallWN", root, wallMat, new Vector3(HX0 - T * 0.5f, my, (oz1 + HZ1 + T) * 0.5f), new Vector3(T, wh, HZ1 + T - oz1));
        float wLH = ROOF - (FLY + 2.60f);
        Box("WallWLintel", root, wallMat, new Vector3(HX0 - T * 0.5f, ROOF - wLH * 0.5f, (oz0 + oz1) * 0.5f), new Vector3(T, wLH, oz1 - oz0));

        // 踢脚线
        float sk = 0.24f;
        Box("SkirtS", root, trimMat, new Vector3(cx, FLY + sk * 0.5f + 0.01f, HZ0 + 0.03f), new Vector3(w, sk, 0.07f));
        Box("SkirtN", root, trimMat, new Vector3(cx, FLY + sk * 0.5f + 0.01f, HZ1 - 0.03f), new Vector3(w, sk, 0.07f));
        Box("SkirtE", root, trimMat, new Vector3(HX1 - 0.03f, FLY + sk * 0.5f + 0.01f, cz), new Vector3(0.07f, sk, d));
        Box("SkirtW", root, trimMat, new Vector3(HX0 + 0.03f, FLY + sk * 0.5f + 0.01f, cz), new Vector3(0.07f, sk, d));

        // 屋顶：中间留 6x6 天窗
        float rx0 = 8.00f, rx1 = 14.00f, rz0 = -2.90f, rz1 = 3.10f;
        float ry = ROOF + 0.15f;
        Box("RoofW", root, whiteMat, new Vector3((HX0 - T + rx0) * 0.5f, ry, cz), new Vector3(rx0 - (HX0 - T), 0.30f, d + T * 2f));
        Box("RoofE", root, whiteMat, new Vector3((rx1 + HX1 + T) * 0.5f, ry, cz), new Vector3(HX1 + T - rx1, 0.30f, d + T * 2f));
        Box("RoofS", root, whiteMat, new Vector3(cx, ry, (HZ0 - T + rz0) * 0.5f), new Vector3(rx1 - rx0, 0.30f, rz0 - (HZ0 - T)));
        Box("RoofN", root, whiteMat, new Vector3(cx, ry, (rz1 + HZ1 + T) * 0.5f), new Vector3(rx1 - rx0, 0.30f, HZ1 + T - rz1));
        for (int i = 0; i < 3; i++)
        {
            float bx = rx0 + (rx1 - rx0) * (i + 1) / 4f;
            Box("SkylightBeam", root, whiteMat, new Vector3(bx, ROOF + 0.10f, (rz0 + rz1) * 0.5f), new Vector3(0.18f, 0.24f, rz1 - rz0));
        }

        // 支撑柱
        float[] cxs = { 5.10f, 11.00f, 16.90f };
        float[] czs = { -7.10f, 0.10f, 7.30f };
        foreach (float px in cxs)
            foreach (float pz in czs)
            {
                if (Mathf.Abs(px - 11f) < 0.1f && Mathf.Abs(pz - 0.1f) < 0.1f) continue;
                Box("HallColumn", root, whiteMat, new Vector3(px, (GY + (FLY - SLAB)) * 0.5f, pz), new Vector3(0.50f, (FLY - SLAB) - GY, 0.50f));
            }

        // 顶部檐带
        Box("CorniceS", root, trimMat, new Vector3(cx, ROOF - 0.20f, HZ0 + 0.06f), new Vector3(w, 0.16f, 0.12f));
        Box("CorniceN", root, trimMat, new Vector3(cx, ROOF - 0.20f, HZ1 - 0.06f), new Vector3(w, 0.16f, 0.12f));
        Box("CorniceE", root, trimMat, new Vector3(HX1 - 0.06f, ROOF - 0.20f, cz), new Vector3(0.12f, 0.16f, d));
        Box("CorniceW", root, trimMat, new Vector3(HX0 + 0.06f, ROOF - 0.20f, cz), new Vector3(0.12f, 0.16f, d));

        // 大厅灯光
        AddLight(root, new Vector3(7.40f, 4.90f, -4.20f));
        AddLight(root, new Vector3(14.60f, 4.90f, -4.20f));
        AddLight(root, new Vector3(7.40f, 4.90f, 4.60f));
        AddLight(root, new Vector3(14.60f, 4.90f, 4.60f));

        // 长凳
        Box("BenchTop", root, stoneMat, new Vector3(11.00f, FLY + 0.46f, -5.40f), new Vector3(3.20f, 0.12f, 0.62f));
        Box("BenchLegA", root, whiteMat, new Vector3(9.70f, FLY + 0.20f, -5.40f), new Vector3(0.16f, 0.40f, 0.50f));
        Box("BenchLegB", root, whiteMat, new Vector3(12.30f, FLY + 0.20f, -5.40f), new Vector3(0.16f, 0.40f, 0.50f));

        // 角落绿植池
        float[] plx = { HX0 + 1.30f, HX1 - 1.30f };
        float[] plz = { HZ0 + 1.30f, HZ1 - 1.30f };
        foreach (float qx in plx)
            foreach (float qz in plz)
            {
                Box("HallPlanter", root, stoneMat, new Vector3(qx, FLY + 0.30f, qz), new Vector3(1.00f, 0.60f, 1.00f));
                Box("HallPlanterSoil", root, plantMat, new Vector3(qx, FLY + 0.62f, qz), new Vector3(0.84f, 0.08f, 0.84f));
                Bush("HallPlanterBush", root, plantMat, new Vector3(qx, FLY + 0.92f, qz), new Vector3(0.78f, 0.62f, 0.78f));
                Bush("HallPlanterBush2", root, plantMat, new Vector3(qx + 0.12f, FLY + 1.28f, qz - 0.10f), new Vector3(0.50f, 0.46f, 0.50f));
            }
    }

    // ---------- 露台 ----------
    static void BuildTerrace(Transform root)
    {
        float tx0 = HX0 - T, tx1 = HX1 + T;
        float tz0 = HZ1 + T, tz1 = 14.20f;
        float cx = (tx0 + tx1) * 0.5f, cz = (tz0 + tz1) * 0.5f;
        float w = tx1 - tx0, d = tz1 - tz0;

        Box("TerraceSlab", root, whiteMat, new Vector3(cx, FLY - SLAB * 0.5f, cz), new Vector3(w, SLAB, d));
        FloorPanel("TerraceFloor", root, stoneMat, new Vector3(cx, FLY + 0.004f, cz), w, d, 0.5f);

        // 女儿墙
        float ph = 1.05f;
        Box("ParapetN", root, wallMat, new Vector3(cx, FLY + ph * 0.5f, tz1 - 0.12f), new Vector3(w, ph, 0.24f));
        Box("ParapetW", root, wallMat, new Vector3(tx0 + 0.12f, FLY + ph * 0.5f, cz), new Vector3(0.24f, ph, d));
        Box("ParapetE", root, wallMat, new Vector3(tx1 - 0.12f, FLY + ph * 0.5f, cz), new Vector3(0.24f, ph, d));
        Box("ParapetCapN", root, stoneMat, new Vector3(cx, FLY + ph + 0.04f, tz1 - 0.12f), new Vector3(w, 0.08f, 0.34f));
        Box("ParapetCapW", root, stoneMat, new Vector3(tx0 + 0.12f, FLY + ph + 0.04f, cz), new Vector3(0.34f, 0.08f, d));
        Box("ParapetCapE", root, stoneMat, new Vector3(tx1 - 0.12f, FLY + ph + 0.04f, cz), new Vector3(0.34f, 0.08f, d));

        // 支柱
        float[] pxs = { tx0 + 0.6f, cx, tx1 - 0.6f };
        foreach (float px in pxs)
        {
            Box("TerraceColumn", root, whiteMat, new Vector3(px, (GY + (FLY - SLAB)) * 0.5f, tz1 - 0.6f), new Vector3(0.45f, (FLY - SLAB) - GY, 0.45f));
            Box("TerraceColumn2", root, whiteMat, new Vector3(px, (GY + (FLY - SLAB)) * 0.5f, tz0 + 1.4f), new Vector3(0.45f, (FLY - SLAB) - GY, 0.45f));
        }
        // 大厅北墙下方的柱
        Box("HallColumnN", root, whiteMat, new Vector3(11.00f, (GY + (FLY - SLAB)) * 0.5f, HZ1 + 0.6f), new Vector3(0.45f, (FLY - SLAB) - GY, 0.45f));

        // 花池
        for (int i = 0; i < 3; i++)
        {
            float px = tx0 + 2.4f + i * 4.6f;
            Box("Planter", root, stoneMat, new Vector3(px, FLY + 0.35f, tz1 - 1.9f), new Vector3(1.20f, 0.70f, 1.20f));
            Box("PlanterSoil", root, plantMat, new Vector3(px, FLY + 0.74f, tz1 - 1.9f), new Vector3(1.00f, 0.10f, 1.00f));
            Bush("PlanterBush", root, plantMat, new Vector3(px, FLY + 1.02f, tz1 - 1.9f), new Vector3(0.94f, 0.66f, 0.94f));
            Bush("PlanterBush2", root, plantMat, new Vector3(px + 0.14f, FLY + 1.42f, tz1 - 1.96f), new Vector3(0.56f, 0.50f, 0.56f));
        }

        // 长凳
        Box("TerrBenchTop", root, stoneMat, new Vector3(cx, FLY + 0.46f, tz0 + 3.2f), new Vector3(3.20f, 0.12f, 0.62f));
        Box("TerrBenchLegA", root, whiteMat, new Vector3(cx - 1.30f, FLY + 0.20f, tz0 + 3.2f), new Vector3(0.16f, 0.40f, 0.50f));
        Box("TerrBenchLegB", root, whiteMat, new Vector3(cx + 1.30f, FLY + 0.20f, tz0 + 3.2f), new Vector3(0.16f, 0.40f, 0.50f));

        // 两侧花池
        foreach (float px2 in new float[] { tx0 + 1.10f, tx1 - 1.10f })
        {
            Box("TerrPlanter", root, stoneMat, new Vector3(px2, FLY + 0.35f, tz0 + 1.60f), new Vector3(1.00f, 0.70f, 1.00f));
            Box("TerrPlanterSoil", root, plantMat, new Vector3(px2, FLY + 0.74f, tz0 + 1.60f), new Vector3(0.84f, 0.10f, 0.84f));
            Bush("TerrPlanterBush", root, plantMat, new Vector3(px2, FLY + 1.02f, tz0 + 1.60f), new Vector3(0.82f, 0.66f, 0.82f));
            Bush("TerrPlanterBush2", root, plantMat, new Vector3(px2 - 0.10f, FLY + 1.40f, tz0 + 1.66f), new Vector3(0.52f, 0.48f, 0.52f));
        }

        // 基座与雕塑
        foreach (float sx in new float[] { cx - 4.40f, cx + 4.40f })
        {
            Box("Plinth", root, stoneMat, new Vector3(sx, FLY + 0.40f, tz0 + 3.90f), new Vector3(1.10f, 0.80f, 1.10f));
            var sc = Box("Sculpture", root, whiteMat, new Vector3(sx, FLY + 1.42f, tz0 + 3.90f), new Vector3(0.46f, 1.24f, 0.46f));
            sc.rotation = Quaternion.Euler(10f, 26f, 7f);
            Box("PlinthCap", root, stoneMat, new Vector3(sx, FLY + 0.86f, tz0 + 3.90f), new Vector3(0.72f, 0.14f, 0.72f));
        }

        AddLight(root, new Vector3(cx, FLY + 2.80f, tz0 + 2.6f));
    }

    // ---------- 室外大楼梯：南立面外挂，一层广场 -> 二层门厅 ----------
    public const float GND = -1.47f;
    public const float ST_X0 = 4.90f, ST_X1 = 10.30f;
    public const float ST_Z_IN = -8.00f, ST_Z_OUT = -9.65f;
    public const float LAND_X1 = 12.60f;
    public const float DOOR_X0 = 10.70f, DOOR_X1 = 12.20f;
    public static float DoorTop { get { return FLY + 2.40f; } }

    static void EnsureReadable()
    {
        string fbx = "Assets/Scenes/gallery/master sketchfab scene 2.fbx";
        var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (mi != null && !mi.isReadable)
        {
            mi.isReadable = true;
            mi.SaveAndReimport();
            Debug.Log("GalleryWing: enabled Read/Write on " + fbx);
        }
    }

    static void BuildOutdoorStair(Transform root)
    {
        int n = 20;
        float rise = (FLY - GND) / n;
        float run = (ST_X1 - ST_X0) / n;
        float cz = (ST_Z_IN + ST_Z_OUT) * 0.5f;
        float wz = ST_Z_IN - ST_Z_OUT;
        for (int i = 0; i < n; i++)
        {
            float x = ST_X0 + run * (i + 0.5f);
            float top = GND + rise * (i + 1);
            Box("Step_" + i, root, stoneMat, new Vector3(x, (GND + top) * 0.5f, cz), new Vector3(run * 1.03f, top - GND, wz));
        }
        // 顶部平台
        float lcx = (ST_X1 + LAND_X1) * 0.5f;
        Box("StairLanding", root, stoneMat, new Vector3(lcx, FLY - 0.14f, cz), new Vector3(LAND_X1 - ST_X1, 0.28f, wz));
        FloorPanel("StairLandingTop", root, stoneMat, new Vector3(lcx, FLY + 0.004f, cz), LAND_X1 - ST_X1, wz, 0.45f);
        Box("LandingColA", root, stoneMat, new Vector3(LAND_X1 - 0.24f, (GND + FLY - 0.28f) * 0.5f, ST_Z_OUT + 0.26f), new Vector3(0.34f, FLY - 0.28f - GND, 0.34f));
        Box("LandingColB", root, stoneMat, new Vector3(LAND_X1 - 0.24f, (GND + FLY - 0.28f) * 0.5f, ST_Z_IN + 0.26f), new Vector3(0.34f, FLY - 0.28f - GND, 0.34f));

        // 栏杆：外侧斜向 + 平台三面
        Railing(root, new Vector3(ST_X0 + 0.05f, GND, ST_Z_OUT + 0.07f), new Vector3(ST_X1, FLY, ST_Z_OUT + 0.07f));
        Railing(root, new Vector3(ST_X1, FLY, ST_Z_OUT + 0.07f), new Vector3(LAND_X1 - 0.08f, FLY, ST_Z_OUT + 0.07f));
        Railing(root, new Vector3(LAND_X1 - 0.08f, FLY, ST_Z_OUT + 0.07f), new Vector3(LAND_X1 - 0.08f, FLY, ST_Z_IN));

        // 楼梯两侧矮挡墙（沿斜坡的梯帮）
        float dx = ST_X1 - ST_X0, dy = FLY - GND;
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
        foreach (float zz in new float[] { ST_Z_IN - 0.10f, ST_Z_OUT + 0.10f })
        {
            var t = Box("StairStringer", root, stoneMat, new Vector3((ST_X0 + ST_X1) * 0.5f, (GND + FLY) * 0.5f + 0.28f, zz), new Vector3(len, 0.56f, 0.20f));
            t.rotation = Quaternion.Euler(0f, 0f, ang);
        }
    }

    static void Railing(Transform root, Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 0.05f) return;
        Vector3 dir = d.normalized;
        var rail = Box("Rail", root, trimMat, a + d * 0.5f + Vector3.up * 1.02f, new Vector3(len, 0.07f, 0.07f));
        rail.rotation = Quaternion.FromToRotation(Vector3.right, dir);
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.15f));
        for (int i = 0; i <= posts; i++)
        {
            Vector3 p = a + d * (i / (float)posts);
            Box("RailPost", root, trimMat, p + Vector3.up * 0.51f, new Vector3(0.05f, 1.02f, 0.05f));
        }
    }

    // ---------- 一层门外广场 ----------
    static void BuildPlaza(Transform root)
    {
        float px0 = -3.00f, px1 = 12.90f;
        float pz0 = -10.60f, pz1 = -2.85f;
        float cx = (px0 + px1) * 0.5f, cz = (pz0 + pz1) * 0.5f;
        Box("PlazaSlab", root, stoneMat, new Vector3(cx, GND - 0.32f, cz), new Vector3(px1 - px0, 0.64f, pz1 - pz0));
        FloorPanel("PlazaPaving", root, stoneMat, new Vector3(cx, GND + 0.006f, cz), px1 - px0, pz1 - pz0, 0.30f);

        // 门前石阶台（覆盖圆弧墙与广场之间的缝隙）
        Box("DoorApronSlab", root, stoneMat, new Vector3(-1.40f, GND - 0.10f, -2.75f), new Vector3(3.20f, 0.20f, 0.95f));
        FloorPanel("DoorApron", root, stoneMat, new Vector3(-1.40f, GND + 0.006f, -2.75f), 3.20f, 0.95f, 0.30f);

        // 广场栏墙
        float ph = 0.95f;
        Box("PlazaEdgeW", root, wallMat, new Vector3(px0 + 0.15f, GND + ph * 0.5f, cz), new Vector3(0.30f, ph, pz1 - pz0 + 0.3f));
        Box("PlazaEdgeS", root, wallMat, new Vector3(cx, GND + ph * 0.5f, pz0 + 0.15f), new Vector3(px1 - px0, ph, 0.30f));
        Box("PlazaEdgeE", root, wallMat, new Vector3(px1 - 0.15f, GND + ph * 0.5f, cz), new Vector3(0.30f, ph, pz1 - pz0 + 0.3f));
        Box("PlazaEdgeN", root, wallMat, new Vector3((2.60f + px1) * 0.5f, GND + ph * 0.5f, pz1 + 0.15f), new Vector3(px1 - 2.60f, ph, 0.30f));
        Box("PlazaCapS", root, stoneMat, new Vector3(cx, GND + ph + 0.04f, pz0 + 0.15f), new Vector3(px1 - px0, 0.08f, 0.42f));

        // 广场绿化与长凳
        foreach (float bx in new float[] { 1.20f, 8.90f })
        {
            Box("PlazaPlanter", root, stoneMat, new Vector3(bx, GND + 0.35f, -4.20f), new Vector3(1.20f, 0.70f, 1.20f));
            Box("PlazaPlanterSoil", root, plantMat, new Vector3(bx, GND + 0.74f, -4.20f), new Vector3(1.00f, 0.10f, 1.00f));
            Bush("PlazaBush", root, plantMat, new Vector3(bx, GND + 1.02f, -4.20f), new Vector3(0.94f, 0.66f, 0.94f));
            Bush("PlazaBush2", root, plantMat, new Vector3(bx + 0.12f, GND + 1.38f, -4.26f), new Vector3(0.52f, 0.46f, 0.52f));
        }
        Box("PlazaBenchTop", root, stoneMat, new Vector3(-1.20f, GND + 0.46f, -6.60f), new Vector3(3.20f, 0.12f, 0.62f));
        Box("PlazaBenchLegA", root, stoneMat, new Vector3(-2.50f, GND + 0.20f, -6.60f), new Vector3(0.16f, 0.40f, 0.50f));
        Box("PlazaBenchLegB", root, stoneMat, new Vector3(0.10f, GND + 0.20f, -6.60f), new Vector3(0.16f, 0.40f, 0.50f));

        AddLight(root, new Vector3(2.00f, GND + 3.20f, -7.20f));
    }

    // ---------- 二层西侧挑台（俯瞰一层圆形展厅） ----------
    static void BuildBalcony(Transform root)
    {
        float bx0 = 3.20f, bx1 = HX0 + 0.10f;
        float bz0 = 1.00f, bz1 = 3.00f;
        float cx = (bx0 + bx1) * 0.5f, cz = (bz0 + bz1) * 0.5f;
        float w = bx1 - bx0, d = bz1 - bz0;
        Box("BalconySlab", root, whiteMat, new Vector3(cx, FLY - SLAB * 0.5f, cz), new Vector3(w, SLAB, d));
        FloorPanel("BalconyFloor", root, woodMat, new Vector3(cx, FLY + 0.004f, cz), w, d, 0.55f);
        // 大厅西墙洞口两侧的墙裙
        Box("BalconyTrimL", root, wallMat, new Vector3(bx1 - 0.05f, (0.75f + 4.20f) * 0.5f, bz0 - 0.14f), new Vector3(0.10f, 3.45f, 0.28f));
        Box("BalconyTrimR", root, wallMat, new Vector3(bx1 - 0.05f, (0.75f + 4.20f) * 0.5f, bz1 + 0.14f), new Vector3(0.10f, 3.45f, 0.28f));
        Railing(root, new Vector3(bx0 + 0.07f, FLY, bz0 + 0.07f), new Vector3(bx0 + 0.07f, FLY, bz1 - 0.07f));
        Railing(root, new Vector3(bx0 + 0.07f, FLY, bz0 + 0.07f), new Vector3(bx1 - 0.10f, FLY, bz0 + 0.07f));
        Railing(root, new Vector3(bx0 + 0.07f, FLY, bz1 - 0.07f), new Vector3(bx1 - 0.10f, FLY, bz1 - 0.07f));
        Box("BalconyBrace", root, whiteMat, new Vector3(bx0 + 0.55f, FLY - 0.85f, cz), new Vector3(0.16f, 1.40f, 0.16f));
    }

    // ---------- 一层南墙开门洞（裁切原模型） ----------
    static void CutDoorOpening()
    {
        var go = GameObject.Find("Building C");
        if (go == null) { Debug.Log("GalleryWing: Building C 未找到，跳过开门"); return; }
        var mf = go.GetComponent<MeshFilter>();
        if (mf == null) { Debug.Log("GalleryWing: Building C 无 MeshFilter"); return; }
        var rec = go.GetComponent<MeshCutRecord>();
        if (rec == null)
        {
            rec = go.AddComponent<MeshCutRecord>();
            rec.original = mf.sharedMesh;
        }
        if (rec.original == null || !rec.original.isReadable)
        {
            Debug.Log("GalleryWing: 网格不可读，门洞无法裁切");
            return;
        }
        var mesh = UnityEngine.Object.Instantiate(rec.original);
        mesh.name = "BuildingC_DoorCut";
        var tr = mf.transform;
        var box = new Bounds(new Vector3(-1.40f, -0.40f, -2.55f), new Vector3(2.80f, 2.24f, 1.90f));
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
        string path = MatDir + "/BuildingC_DoorCut.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        mf.sharedMesh = mesh;
        rec.cut = mesh;
        Debug.Log("GalleryWing: 门洞裁切移除三角形 " + removed);
    }

    static void BuildDoorFrame(Transform root)
    {
        // 门套包住圆弧墙的裁切口：两侧立柱 + 门楣 + 雨篷
        Box("DoorPostL", root, trimMat, new Vector3(-2.72f, -0.35f, -2.70f), new Vector3(0.36f, 2.24f, 0.86f));
        Box("DoorPostR", root, trimMat, new Vector3(-0.08f, -0.35f, -2.70f), new Vector3(0.36f, 2.24f, 0.86f));
        Box("DoorLintel", root, trimMat, new Vector3(-1.40f, 0.62f, -2.70f), new Vector3(3.00f, 0.26f, 0.86f));
        Box("DoorCanopy", root, stoneMat, new Vector3(-1.40f, 0.86f, -3.05f), new Vector3(3.40f, 0.14f, 1.30f));
        Box("DoorCanopyStripe", root, trimMat, new Vector3(-1.40f, 0.80f, -3.66f), new Vector3(3.40f, 0.06f, 0.06f));
        // 门口指示牌
        Box("DoorSign", root, trimMat, new Vector3(0.62f, -0.55f, -2.62f), new Vector3(0.06f, 0.70f, 0.55f));
    }

    // ---------- 键鼠行走 ----------
    static void BuildKeyboardWalk()
    {
        var rigGo = GameObject.Find("XR Origin Hands (XR Rig)");
        if (rigGo == null) return;
        var kw = rigGo.GetComponent<KeyboardWalk>();
        if (kw == null) kw = rigGo.AddComponent<KeyboardWalk>();
        kw.rig = rigGo.transform;
        kw.cam = Camera.main;
        kw.speed = 2.4f;
    }

    // ---------- 画作位置 ----------
    static void FillSpots()
    {
        string dir = TexDir + "/画作素材/";
        float y = FLY + 1.50f;

        Add(dir + "《俄耳甫斯与欧律狄克》.png", "俄耳甫斯与欧律狄克", new Vector3(6.80f, y, HZ0), new Vector3(0f, 0f, 1f));
        Add(dir + "《俄耳甫斯引领欧律狄克走出冥界》.png", "俄耳甫斯引领欧律狄克走出冥界", new Vector3(8.60f, y, HZ0), new Vector3(0f, 0f, 1f));
        Add(dir + "《俄耳甫斯试图挽留欧律狄克》2.png", "俄耳甫斯试图挽留欧律狄克", new Vector3(15.20f, y, HZ0), new Vector3(0f, 0f, 1f));

        Add(dir + "《俄耳甫斯试图挽留欧律狄克》3.png", "俄耳甫斯挽留欧律狄克（习作）", new Vector3(HX1, y, -4.60f), new Vector3(-1f, 0f, 0f));
        Add(dir + "《宁芙发现俄耳甫斯的头颅》.png", "宁芙发现俄耳甫斯的头颅", new Vector3(HX1, y, 0.10f), new Vector3(-1f, 0f, 0f));
        Add(dir + "《摩涅莫绪涅（记忆女神）》.png", "摩涅莫绪涅（记忆女神）", new Vector3(HX1, y, 4.80f), new Vector3(-1f, 0f, 0f));

        Add(dir + "《普罗塞尔皮娜》.png", "普罗塞尔皮娜", new Vector3(6.40f, y, HZ1), new Vector3(0f, 0f, -1f));
        Add(dir + "《死之岛》.png", "死之岛", new Vector3(8.80f, y, HZ1), new Vector3(0f, 0f, -1f));
        Add(dir + "《阿刻戎河的亡灵》.jpg", "阿刻戎河的亡灵", new Vector3(15.40f, y, HZ1), new Vector3(0f, 0f, -1f));

        Add(TexDir + "/butterfly baked.jpeg", "蝴蝶", new Vector3(HX0, y, -5.20f), new Vector3(1f, 0f, 0f));
        Add(TexDir + "/hollu manual bake.jpeg", "Hollu 肖像", new Vector3(HX0, y, -2.40f), new Vector3(1f, 0f, 0f));
        Add(TexDir + "/jag manual bake.jpeg", "Jag 速写", new Vector3(HX0, y, 5.60f), new Vector3(1f, 0f, 0f));
    }

    static void Add(string texPath, string title, Vector3 pos, Vector3 normal)
    {
        Spots.Add(new Spot { texPath = texPath, title = title, artist = "馆藏作品", pos = pos, normal = normal });
    }

    // ---------- 基元 ----------
    static void AddLight(Transform root, Vector3 pos)
    {
        var go = new GameObject("WingLight");
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 14f;
        l.intensity = 2.6f;
        l.color = new Color(1f, 0.95f, 0.86f);
    }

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

    static Transform Bush(string name, Transform parent, Material mat, Vector3 center, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go.transform;
    }

    static void FloorPanel(string name, Transform parent, Material mat, Vector3 center, float w, float d, float uvPerMeter)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        var mesh = new Mesh();
        mesh.name = name;
        float hw = w * 0.5f, hd = d * 0.5f;
        mesh.vertices = new Vector3[]
        {
            new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd), new Vector3(hw, 0f, hd), new Vector3(-hw, 0f, hd)
        };
        mesh.uv = new Vector2[]
        {
            new Vector2(0f, 0f), new Vector2(w * uvPerMeter, 0f), new Vector2(w * uvPerMeter, d * uvPerMeter), new Vector2(0f, d * uvPerMeter)
        };
        mesh.normals = new Vector3[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.triangles = new int[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateBounds();
        mf.sharedMesh = mesh;
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = mesh;
    }

    static Material Lit(string file, Color c, float metallic, float smooth)
    {
        string path = MatDir + "/" + file + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Wood()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/wood.jpg");
        string path = MatDir + "/WingFloor.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.93f, 0.89f, 0.82f));
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.20f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
