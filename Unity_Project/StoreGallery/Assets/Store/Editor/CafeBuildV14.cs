// 一次性：咖啡店开关改成整块面板（与便利店同款）+ 收窄射灯 + 出图（v14）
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
public static class CafeBuildV14
{
    const string Marker = "Assets/Store/.cafe_build_v14";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";

    static CafeBuildV14() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v14"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v14_error.txt"), e.ToString()); Debug.LogError("[CAFE-V14] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var lp = GameObject.Find("CAFE_Lights");
        Light[] lights = lp != null ? lp.GetComponentsInChildren<Light>(true) : new Light[0];
        var root = GameObject.Find("CAFE_Root");

        // 1. 清掉旧开关
        foreach (var n in new[] { "CAFE_LightSwitch", "CAFE_SwitchPanel" })
        {
            var g = GameObject.Find(n);
            if (g != null) Object.DestroyImmediate(g);
        }

        // 2. 找便利店的面板整体
        GameObject srcPanel = null;
        Transform srcBtn = null;
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null || mb.GetType().Name != "LightSwitch") continue;
            srcBtn = mb.transform;
            srcPanel = mb.transform.parent != null ? mb.transform.parent.gameObject : mb.transform.gameObject;
            sb.AppendLine($"样板: 按钮={srcBtn.name} 面板={srcPanel.name}");
            break;
        }

        Transform newBtn = null;
        if (srcPanel != null && srcBtn != null)
        {
            var clone = Object.Instantiate(srcPanel);
            clone.name = "CAFE_SwitchPanel";
            var btnWorld = srcBtn.position;
            var delta = new Vector3(-6.28f, 1.10f, -3.075f) - btnWorld;
            clone.transform.position += delta;
            clone.transform.rotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;
            newBtn = clone.transform.Find(srcBtn.name);
            if (newBtn == null) newBtn = clone.transform;

            var comp = newBtn.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "LightSwitch");
            if (comp != null)
            {
                var so = new SerializedObject(comp);
                var lpProp = so.FindProperty("lights");
                if (lpProp != null)
                {
                    lpProp.arraySize = lights.Length;
                    for (int i = 0; i < lights.Length; i++) lpProp.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
                }
                var amb = so.FindProperty("affectAmbient"); if (amb != null) amb.boolValue = false;
                var st = so.FindProperty("startOn"); if (st != null) st.boolValue = true;

                var emiss = so.FindProperty("emissive");
                if (emiss != null && root != null)
                {
                    var shades = root.GetComponentsInChildren<Renderer>(true)
                        .Where(r => r.name.Contains("LampShade") || r.name.Contains("SconceBody")
                                 || r.name.Contains("RWallLamp") || r.name.Contains("Downlight")).ToArray();
                    emiss.arraySize = shades.Length;
                    for (int i = 0; i < shades.Length; i++)
                        emiss.GetArrayElementAtIndex(i).objectReferenceValue = shades[i];
                }
                var signs = so.FindProperty("signs");
                if (signs != null)
                {
                    var signR = root.GetComponentsInChildren<Renderer>(true)
                        .Where(r => r.name == "SM_Cafe_Sign").ToArray();
                    signs.arraySize = signR.Length;
                    for (int i = 0; i < signR.Length; i++)
                        signs.GetArrayElementAtIndex(i).objectReferenceValue = signR[i];
                }
                so.ApplyModifiedProperties();
                sb.AppendLine($"面板已建 @ {newBtn.position}，灯 {lights.Length} 盏");
            }
            else sb.AppendLine("[警告] 克隆面板上没找到 LightSwitch");
        }

        // 3. 射灯收窄，减少右墙光斑
        if (lp != null)
        {
            var t = lp.transform.Find("LGT_Cafe_OrderSpot");
            if (t != null)
            {
                var l = t.GetComponent<Light>();
                if (l != null) { l.intensity = 1.3f; l.spotAngle = 42f; l.innerSpotAngle = 22f; l.range = 2.4f; }
            }
            var e = lp.transform.Find("LGT_Cafe_Sconce");
            if (e != null)
            {
                var l = e.GetComponent<Light>();
                if (l != null) { l.intensity = 1.4f; l.spotAngle = 90f; }
            }
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_v14_01_店内开灯",   new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_v14_02_开关特写",   new Vector3(-6.85f, 1.15f,  -2.30f), new Vector3(-6.28f, 1.10f, -3.08f), 40f),
            ("cafe_v14_03_开关立面",   new Vector3(-6.28f, 1.10f,  -1.60f), new Vector3(-6.28f, 1.10f, -3.08f), 38f),
            ("cafe_v14_04_门内视角",   new Vector3(-7.15f, 1.60f,  -2.90f), new Vector3(-6.30f, 1.15f, -3.05f), 55f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);

        // 关灯：把灯和自发光一起压掉
        var savedL = lights.Select(l => l.enabled).ToArray();
        foreach (var l in lights) l.enabled = false;
        var shadeRends = root.GetComponentsInChildren<Renderer>(true)
            .Where(r => r.name.Contains("LampShade") || r.name.Contains("SconceBody")
                     || r.name.Contains("RWallLamp") || r.name.Contains("Downlight")).ToArray();
        var savedEm = shadeRends.Select(r => r.material.GetColor("_EmissionColor")).ToArray();
        foreach (var r in shadeRends) r.material.SetColor("_EmissionColor", Color.black);
        var signR2 = root.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "SM_Cafe_Sign");
        Color signEm = Color.black; Color signBase = Color.white;
        if (signR2 != null) { signEm = signR2.material.GetColor("_EmissionColor"); signBase = signR2.material.GetColor("_BaseColor"); signR2.material.SetColor("_EmissionColor", Color.black); signR2.material.SetColor("_BaseColor", signBase * .35f); }
        Shot(sb, "cafe_v14_05_关灯", new Vector3(-7.05f, 1.60f, -2.55f), new Vector3(-7.05f, 1.30f, 2.60f), 62f);
        Shot(sb, "cafe_v14_06_关灯门面", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f);
        for (int i = 0; i < lights.Length; i++) lights[i].enabled = savedL[i];
        for (int i = 0; i < shadeRends.Length; i++) shadeRends[i].material.SetColor("_EmissionColor", savedEm[i]);
        if (signR2 != null) { signR2.material.SetColor("_EmissionColor", signEm); signR2.material.SetColor("_BaseColor", signBase); }

        File.WriteAllText(Path.Combine(Dir, "cafe_build_v14.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam14");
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
