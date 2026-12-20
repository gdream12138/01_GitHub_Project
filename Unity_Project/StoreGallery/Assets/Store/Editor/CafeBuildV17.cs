// 一次性：屏幕并入开关 + 街道全景/回望复核 + 碰撞核对（v17）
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
public static class CafeBuildV17
{
    const string Marker = "Assets/Store/.cafe_build_v17";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";

    static CafeBuildV17() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v17"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v17_error.txt"), e.ToString()); Debug.LogError("[CAFE-V17] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");
        var lp = GameObject.Find("CAFE_Lights");
        var panel = GameObject.Find("CAFE_SwitchPanel");
        Light[] lights = lp != null ? lp.GetComponentsInChildren<Light>(true) : new Light[0];

        // 屏幕也随开关走
        if (panel != null && root != null)
        {
            var btn = panel.transform.Find("CAFE_SwitchBtn");
            var comp = btn != null ? btn.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "LightSwitch") : null;
            if (comp != null)
            {
                var so = new SerializedObject(comp);
                var emiss = so.FindProperty("emissive");
                if (emiss != null)
                {
                    var glows = root.GetComponentsInChildren<Renderer>(true)
                        .Where(x => x.name.Contains("LampShade") || x.name.Contains("SconceBody")
                                 || x.name.Contains("RWallLamp") || x.name.Contains("Downlight")
                                 || x.name == "SM_Cafe_OrderScreenUI" || x.name == "SM_Cafe_RegisterScreen"
                                 || x.name == "SM_Cafe_ShelfLightStrip").ToArray();
                    emiss.arraySize = glows.Length;
                    for (int i = 0; i < glows.Length; i++) emiss.GetArrayElementAtIndex(i).objectReferenceValue = glows[i];
                    so.ApplyModifiedProperties();
                    sb.AppendLine($"发光件重挂 {glows.Length} 个（含点单屏/收银屏/灯带）");
                }
            }
        }

        // 碰撞核对
        var colRoot = GameObject.Find("CAFE_Colliders");
        sb.AppendLine("CAFE_Colliders: " + (colRoot != null ? colRoot.transform.childCount + " 个子物体（含地面）" : "缺失"));
        if (colRoot != null)
            foreach (Transform c in colRoot.transform)
            {
                var b = c.GetComponent<BoxCollider>();
                sb.AppendLine($"  {c.name} center={b?.center} size={b?.size}");
            }
        var aw = GameObject.Find("Street_AirWall_ShopL");
        var awb = GameObject.Find("Street_AirWall_ShopL_B");
        sb.AppendLine($"AirWall_ShopL={aw?.GetComponent<BoxCollider>()?.size}  ShopL_B={awb?.GetComponent<BoxCollider>()?.size}");
        var ta = GameObject.Find("Cafe_TeleportArea");
        sb.AppendLine("Cafe_TeleportArea: " + (ta != null ? ta.GetComponents<Component>().Select(c => c.GetType().Name).Aggregate((a, b2) => a + "," + b2) : "缺失"));
        var btn2 = panel != null ? panel.transform.Find("CAFE_SwitchBtn") : null;
        if (btn2 != null)
        {
            var bc = btn2.GetComponent<BoxCollider>();
            sb.AppendLine($"开关按钮 collider={(bc != null ? bc.size.ToString() : "无")} 交互件={string.Join(",", btn2.GetComponents<Component>().Select(c => c.GetType().Name))}");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_final_u_06_街道两店", new Vector3(-4.20f, 2.10f, -14.00f), new Vector3(-3.60f, 1.60f, -3.20f), 42f),
            ("cafe_final_u_07_回望门口", new Vector3(-7.05f, 1.62f,   2.60f), new Vector3(-7.05f, 1.40f, -3.20f), 62f),
            ("cafe_final_u_08_吧台近景", new Vector3(-7.00f, 1.55f,   1.05f), new Vector3(-6.95f, 1.05f,  3.70f), 60f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);
        File.WriteAllText(Path.Combine(Dir, "cafe_build_v17.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam17");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 300f;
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
