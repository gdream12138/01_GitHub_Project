// 一次性：天花过曝修正（灯改 Spot）+ 外墙立面重做 + 咖啡店独立灯光开关 + 出图（v12）
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeBuildV12
{
    const string Marker = "Assets/Store/.cafe_build_v12";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV12() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v12"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v12_error.txt"), e.ToString()); Debug.LogError("[CAFE-V12] " + e); }
    }

    static Material EnsureMat(string name, Color c, float smooth, float met)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Store/Materials", "Cafe");
        var path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", met);
        m.DisableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
        m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = -1;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Slab(string name, Transform parent, Vector3 center, Vector3 size, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = center;
        g.transform.localScale = size;
        var r = g.GetComponent<Renderer>();
        if (mat != null) r.sharedMaterial = mat;
        return g;
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");

        // ---------- 1. 灯改 Spot ----------
        var lp = GameObject.Find("CAFE_Lights");
        if (lp != null)
        {
            var defs = new (string name, float inten, float range, float angle, float inner, Vector3? euler)[] {
                ("LGT_Cafe_01",        4.5f, 4.5f, 115f, 70f, new Vector3(90, 0, 0)),
                ("LGT_Cafe_02",        4.5f, 4.5f, 115f, 70f, new Vector3(90, 0, 0)),
                ("LGT_Cafe_03",        5.0f, 4.6f, 115f, 70f, new Vector3(90, 0, 0)),
                ("LGT_Cafe_Entry",     4.0f, 4.2f, 105f, 65f, new Vector3(90, 0, 0)),
                ("LGT_Cafe_OrderSpot", 2.2f, 2.8f,  55f, 30f, new Vector3(90, 0, 0)),
                ("LGT_Cafe_Sconce",    1.8f, 2.6f,  95f, 55f, new Vector3(0, 270, 0)),
            };
            foreach (var d in defs)
            {
                var t = lp.transform.Find(d.name);
                if (t == null) continue;
                var l = t.GetComponent<Light>();
                if (l == null) continue;
                l.type = LightType.Spot;
                l.intensity = d.inten;
                l.range = d.range;
                l.spotAngle = d.angle;
                l.innerSpotAngle = d.inner;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.40f;
                l.color = new Color(1f, .86f, .70f);
                if (d.euler.HasValue) t.localRotation = Quaternion.Euler(d.euler.Value);
            }
            sb.AppendLine("灯光已改为聚光（天花板不再过曝）");
        }

        // ---------- 2. 外墙立面 ----------
        var facadeMat = EnsureMat("M_Cafe_Facade", new Color(.70f, .685f, .645f, 1f), .18f, 0f);
        var baseMat = EnsureMat("M_Cafe_BaseStone", new Color(.30f, .295f, .285f, 1f), .30f, 0f);
        var corniceMat = EnsureMat("M_Cafe_Cornice", new Color(.80f, .79f, .765f, 1f), .20f, 0f);

        int wallCount = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("SM_SelfWall_Cafe")))
        { r.sharedMaterial = facadeMat; wallCount++; }

        var facadeGrp = GameObject.Find("CAFE_FacadeTrim");
        if (facadeGrp == null) facadeGrp = new GameObject("CAFE_FacadeTrim");
        else
        {
            foreach (Transform c in facadeGrp.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
        }
        var fg = facadeGrp.transform;

        // 踢脚：门洞两侧各一段（Y 0..0.32）
        Slab("SM_Cafe_Plinth_L", fg, new Vector3(-8.45f, .16f, -3.175f), new Vector3(1.20f, .32f, .05f), baseMat);
        Slab("SM_Cafe_Plinth_R", fg, new Vector3(-5.725f, .16f, -3.175f), new Vector3(1.45f, .32f, .05f), baseMat);
        // 檐口：整段顶部（Y 3.28..3.60）
        Slab("SM_Cafe_Cornice", fg, new Vector3(-7.025f, 3.44f, -3.185f), new Vector3(4.05f, .32f, .07f), corniceMat);
        // 门两侧壁柱
        Slab("SM_Cafe_Pilaster_L", fg, new Vector3(-8.02f, 1.30f, -3.175f), new Vector3(.14f, 2.30f, .05f), corniceMat);
        Slab("SM_Cafe_Pilaster_R", fg, new Vector3(-6.28f, 1.30f, -3.175f), new Vector3(.14f, 2.30f, .05f), corniceMat);
        sb.AppendLine($"外墙: {wallCount} 段改浅暖灰，加踢脚/檐口/壁柱");

        // ---------- 3. 独立灯光开关 ----------
        var oldSw = GameObject.Find("CAFE_LightSwitch");
        if (oldSw != null) Object.DestroyImmediate(oldSw);
        Light[] lights = lp != null ? lp.GetComponentsInChildren<Light>(true) : new Light[0];
        GameObject srcSw = null;
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb != null && mb.GetType().Name == "LightSwitch" && mb.gameObject.name.StartsWith("SM_SwitchPanel"))
            { srcSw = mb.gameObject; break; }
        }
        if (srcSw != null)
        {
            var clone = Object.Instantiate(srcSw, srcSw.transform.parent);
            clone.name = "CAFE_LightSwitch";
            clone.transform.position = new Vector3(-6.28f, 1.10f, -3.075f);
            clone.transform.rotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;

            var comp = clone.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "LightSwitch");
            if (comp != null)
            {
                var so = new SerializedObject(comp);
                var lpProp = so.FindProperty("lights");
                if (lpProp != null)
                {
                    lpProp.arraySize = lights.Length;
                    for (int i = 0; i < lights.Length; i++)
                        lpProp.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
                }
                var amb = so.FindProperty("affectAmbient");
                if (amb != null) amb.boolValue = false;
                var startOn = so.FindProperty("startOn");
                if (startOn != null) startOn.boolValue = true;
                var lightsLen = lights.Length;

                // 灯罩自发光件：关灯时一起灭
                var emissProp = so.FindProperty("emissive");
                if (emissProp != null && root != null)
                {
                    var shades = root.GetComponentsInChildren<Renderer>(true)
                        .Where(r => r.name.Contains("LampShade") || r.name.Contains("SconceBody")
                                 || r.name.Contains("RWallLamp") || r.name.Contains("Downlight")).ToArray();
                    emissProp.arraySize = shades.Length;
                    for (int i = 0; i < shades.Length; i++)
                        emissProp.GetArrayElementAtIndex(i).objectReferenceValue = shades[i];
                    sb.AppendLine($"开关自发光件: {shades.Length}");
                }
                so.ApplyModifiedProperties();
                sb.AppendLine($"咖啡店开关已建，controls {lightsLen} 盏灯，affectAmbient=false");
            }
            else sb.AppendLine("[警告] 复制体上没有 LightSwitch 组件");
        }
        else sb.AppendLine("[警告] 未找到样板开关 SM_SwitchPanel_Btn01");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        // ---------- 4. 出图 ----------
        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_v12_01_街道正视", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f),
            ("cafe_v12_02_街景整体", new Vector3(-1.20f, 2.60f,  -8.40f), new Vector3(-6.40f, 1.30f, -2.80f), 55f),
            ("cafe_v12_03_店内开灯", new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_v12_04_开关特写", new Vector3(-6.28f, 1.20f,  -4.20f), new Vector3(-6.28f, 1.10f, -3.08f), 40f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);

        // 关灯对照
        var saved = lights.Select(l => l.enabled).ToArray();
        foreach (var l in lights) l.enabled = false;
        Shot(sb, "cafe_v12_05_店内关灯", new Vector3(-7.05f, 1.60f, -2.55f), new Vector3(-7.05f, 1.30f, 2.60f), 62f);
        for (int i = 0; i < lights.Length; i++) lights[i].enabled = saved[i];

        File.WriteAllText(Path.Combine(Dir, "cafe_build_v12.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam12");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 300f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.renderType = CameraRenderType.Base;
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
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        sb.AppendLine("shot " + name);
    }
}
