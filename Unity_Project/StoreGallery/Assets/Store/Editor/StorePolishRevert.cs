// CS423 —— 把便利店的"场景打磨"改动全部回滚（一次性脚本）
// 回滚项：静态标记 / 反射探针 / 光照探针 / 冷柜溢光 / 灯光参数与位置 / 灯箱材质 /
//         玻璃材质 / URP 资产参数 / 环境光强度
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StorePolishRevert
{
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.store_revert_v1";
    const string OutDir = @"D:\CS423期末项目资源\06_Preview";
    const string Report = @"D:\CS423期末项目资源\06_Preview\store_revert.txt";

    static double deadline;

    static StorePolishRevert()
    {
        if (File.Exists(Marker)) return;
        deadline = EditorApplication.timeSinceStartup + 7200.0;
        EditorApplication.update += Poll;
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

        EditorApplication.update -= Poll;
        try
        {
            Run();
            File.WriteAllText(Marker, "v1");
        }
        catch (Exception e)
        {
            File.WriteAllText(Report, "FAILED\n" + e);
            Debug.LogError("[REVERT] 失败: " + e);
        }
    }

    [MenuItem("Tools/CS423/回滚便利店打磨")]
    public static void RunFromMenu()
    {
        if (File.Exists(Marker)) File.Delete(Marker);
        Run();
    }

    static void Run()
    {
        var sb = new StringBuilder();
        if (!Directory.Exists(OutDir)) Directory.CreateDirectory(OutDir);

        Scene store;
        bool ownScene = false;
        if (SceneManager.GetActiveScene().path == ScenePath) store = SceneManager.GetActiveScene();
        else
        {
            store = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            ownScene = true;
        }
        SceneManager.SetActiveScene(store);

        // 1) 清掉静态标记（原来全场景都是 0）
        int cleared = 0;
        foreach (var root in store.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0)
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    cleared++;
                }
            }
        sb.AppendLine("【1】清掉静态标记: " + cleared + " 个");

        // 2) 删掉新增的探针与溢光灯
        var kill = new[] { "REFL_Probe_Store", "LIGHT_Probes", "LIGHT_Fridge_Cold" };
        var victims = new System.Collections.Generic.List<GameObject>();
        foreach (var root in store.GetRootGameObjects())
        {
            if (root == null) continue;
            foreach (var k in kill)
            {
                if (root.name == k) { victims.Add(root); break; }
                var hit = root.transform.Find(k);
                if (hit != null) { victims.Add(hit.gameObject); break; }
            }
        }
        foreach (var v in victims)
        {
            if (v == null) continue;
            string vn = v.name;
            UnityEngine.Object.DestroyImmediate(v);
            sb.AppendLine("【2】删除 " + vn);
        }

        // 3) 灯光还原（点光位置取自 StoreSceneBuilder.cs 建场景时的坐标：y=2.66）
        int pt = 0, dir = 0;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.gameObject.scene != store) continue;
            string nm = l.gameObject.name;

            if (l.type == LightType.Point)
            {
                l.color = new Color(1f, 0.96f, 0.90f);
                l.intensity = 2.2f;
                l.range = 5.5f;
                l.shadows = LightShadows.None;
                var p = l.transform.position;
                l.transform.position = new Vector3(p.x, 2.66f, p.z);
                pt++;
            }
            else if (l.type == LightType.Directional)
            {
                if (nm == "LGT_Sun")
                {
                    l.color = new Color(1f, 0.98f, 0.94f);
                    l.intensity = 1.05f;
                    l.shadows = LightShadows.Soft;
                    dir++;
                }
                else
                {
                    l.color = new Color(0.92f, 0.95f, 1f);
                    l.intensity = 0.62f;
                    l.shadows = LightShadows.None;
                    dir++;
                }
            }
        }
        RenderSettings.ambientIntensity = 1.0f;
        sb.AppendLine(string.Format("【3】点光 {0} 盏→2.2/5.5m/暖白，y=2.66；平行光 {1} 盏已还原；环境光强度→1.0", pt, dir));

        // 4) 灯箱材质还原成 M_Plastic（建场景时的白塑料灯板）
        var plastic = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Plastic.mat");
        int mHit = 0;
        foreach (var root in store.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name.StartsWith("SM_LightPanel") || r.gameObject.name.StartsWith("SM_Fridge_Lightbox"))
                {
                    if (plastic != null) { r.sharedMaterial = plastic; mHit++; }
                }
            }
        sb.AppendLine("【4】灯板/灯箱材质还原为 M_Plastic: " + mHit + " 个");

        // 5) 删掉新增的发光材质资产
        foreach (var p in new[] { "Assets/Store/Materials/M_LightPanel_Warm.mat", "Assets/Store/Materials/M_Fridge_Lightbox_Cool.mat" })
            if (AssetDatabase.LoadAssetAtPath<Material>(p) != null) { AssetDatabase.DeleteAsset(p); sb.AppendLine("【5】删除材质资产 " + p); }

        // 6) 玻璃材质逐项还原
        RestoreGlass(sb);
        AssetDatabase.SaveAssets();

        // 7) URP 资产参数还原
        var guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
        foreach (var g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            if (!path.StartsWith("Assets/")) continue;
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (asset == null) continue;
            var so = new SerializedObject(asset);
            SetInt(so, "m_MainLightShadowmapResolution", 2048);
            SetInt(so, "m_ShadowCascadeCount", 4);
            SetFloat(so, "m_ShadowDistance", 50f);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetBool(so, "m_AdditionalLightShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            sb.AppendLine("【7】URP 还原: " + path);
        }
        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(store);
        EditorSceneManager.SaveScene(store);

        try { Shots(store, sb); } catch (Exception e) { sb.AppendLine("截图失败: " + e.Message); }

        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[REVERT] 完成\n" + sb);

        if (ownScene)
        {
            EditorSceneManager.CloseScene(store, true);
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath("Assets/Gallery/Scenes/SampleScene.unity"));
        }
    }

    static void RestoreGlass(StringBuilder sb)
    {
        // M_Env_Glass
        var g1 = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Env_Glass.mat");
        if (g1 != null)
        {
            g1.SetColor("_BaseColor", new Color(0.88f, 0.92f, 0.94f, 0.10f));
            SetF(g1, "_AlphaClip", 0f);
            SetF(g1, "_Blend", 0f);
            SetF(g1, "_BlendModePreserveSpecular", 1f);
            SetF(g1, "_Cull", 2f);
            SetF(g1, "_DstBlend", 10f);
            SetF(g1, "_DstBlendAlpha", 10f);
            SetF(g1, "_EnvironmentReflections", 0f);
            SetF(g1, "_Metallic", 0f);
            SetF(g1, "_QueueOffset", 0f);
            SetF(g1, "_ReceiveShadows", 1f);
            SetF(g1, "_Smoothness", 0.16f);
            SetF(g1, "_SmoothnessTextureChannel", 0f);
            SetF(g1, "_SrcBlend", 1f);
            SetF(g1, "_SrcBlendAlpha", 1f);
            SetF(g1, "_Surface", 1f);
            SetF(g1, "_ZWrite", 0f);
            g1.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            g1.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            g1.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            g1.renderQueue = 3000;
            EditorUtility.SetDirty(g1);
            sb.AppendLine("【6】M_Env_Glass 已还原");
        }

        // M_Env_GlassFridge
        var g2 = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Env_GlassFridge.mat");
        if (g2 != null)
        {
            g2.SetColor("_BaseColor", new Color(0.34f, 0.40f, 0.44f, 0.28f));
            SetF(g2, "_AlphaClip", 0f);
            SetF(g2, "_Blend", 0f);
            SetF(g2, "_BlendModePreserveSpecular", 1f);
            SetF(g2, "_Cull", 2f);
            SetF(g2, "_DstBlend", 10f);
            SetF(g2, "_DstBlendAlpha", 10f);
            SetF(g2, "_EnvironmentReflections", 1f);
            SetF(g2, "_Metallic", 0f);
            SetF(g2, "_QueueOffset", 0f);
            SetF(g2, "_ReceiveShadows", 1f);
            SetF(g2, "_Smoothness", 0.2f);
            SetF(g2, "_SmoothnessTextureChannel", 0f);
            SetF(g2, "_SrcBlend", 1f);
            SetF(g2, "_SrcBlendAlpha", 1f);
            SetF(g2, "_Surface", 1f);
            SetF(g2, "_ZWrite", 0f);
            g2.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            g2.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            g2.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            g2.renderQueue = 3000;
            EditorUtility.SetDirty(g2);
            sb.AppendLine("【6】M_Env_GlassFridge 已还原");
        }

        // M_Block_Glass（不透明玻璃砖，只还原平滑度）
        var g3 = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Block_Glass.mat");
        if (g3 != null)
        {
            SetF(g3, "_Smoothness", 0.74f);
            SetF(g3, "_EnvironmentReflections", 1f);
            SetF(g3, "_SpecularHighlights", 1f);
            EditorUtility.SetDirty(g3);
            sb.AppendLine("【6】M_Block_Glass 平滑度→0.74");
        }
    }

    static void SetF(Material m, string prop, float v) { if (m.HasProperty(prop)) m.SetFloat(prop, v); }
    static void SetInt(SerializedObject so, string prop, int v) { var p = so.FindProperty(prop); if (p != null) p.intValue = v; }
    static void SetFloat(SerializedObject so, string prop, float v) { var p = so.FindProperty(prop); if (p != null) p.floatValue = v; }
    static void SetBool(SerializedObject so, string prop, bool v) { var p = so.FindProperty(prop); if (p != null) p.boolValue = v; }

    static void Shots(Scene scene, StringBuilder sb)
    {
        Bounds shell = new Bounds(new Vector3(0f, 1.5f, 0f), new Vector3(8f, 3f, 10f));
        bool has = false;
        Vector3 glassC = Vector3.zero, doorDir = Vector3.zero;
        bool hasGlass = false;

        foreach (var root in scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string nm = r.gameObject.name;
                if (nm.StartsWith("SM_Wall") || nm.StartsWith("SM_Ceiling") || nm.StartsWith("SM_Counter"))
                {
                    if (!has) { shell = r.bounds; has = true; } else shell.Encapsulate(r.bounds);
                }
                if (nm == "SM_Fridge_Glass") { glassC = r.bounds.center; hasGlass = true; }
                else if (nm.StartsWith("SM_FridgeDoor") && hasGlass) doorDir += r.bounds.center - glassC;
            }
        doorDir.y = 0f;
        if (doorDir.sqrMagnitude < 0.01f) doorDir = new Vector3(0f, 0f, 1f);
        doorDir.Normalize();

        Vector3 c = new Vector3(shell.center.x, 1.15f, shell.center.z);
        Shoot("store_revert_01_卖场.png", new Vector3(shell.max.x - 1.0f, 1.55f, shell.max.z - 1.0f), c, 76f);
        Shoot("store_revert_02_冷柜.png", glassC + doorDir * 2.0f + Vector3.up * 0.30f, glassC + Vector3.up * 0.05f, 58f);
        sb.AppendLine("截图: store_revert_01..02");
    }

    static void Shoot(string file, Vector3 pos, Vector3 target, float vfov)
    {
        const int W = 1600, H = 1000;
        var go = new GameObject("ShotCam_Temp");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(target);
        cam.fieldOfView = vfov;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 1f);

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

        UnityEngine.Object.DestroyImmediate(tex);
        cam.targetTexture = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }
}
