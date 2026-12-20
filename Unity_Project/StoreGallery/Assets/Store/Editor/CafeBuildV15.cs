// 一次性：删掉误克隆的整组环境道具，改成自建小面板 + 出图（v15）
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
public static class CafeBuildV15
{
    const string Marker = "Assets/Store/.cafe_build_v15";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";

    static CafeBuildV15() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v15"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v15_error.txt"), e.ToString()); Debug.LogError("[CAFE-V15] " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");
        var lp = GameObject.Find("CAFE_Lights");
        Light[] lights = lp != null ? lp.GetComponentsInChildren<Light>(true) : new Light[0];

        // 1. 清掉误克隆
        foreach (var n in new[] { "CAFE_SwitchPanel", "CAFE_LightSwitch" })
        {
            var g = GameObject.Find(n);
            if (g != null) { Object.DestroyImmediate(g); sb.AppendLine("删除 " + n); }
        }
        // 兜底：若仍有重复的冰箱门被带进咖啡店（位置在店内），一并清掉
        var intruders = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => (t.name.StartsWith("SM_FridgeDoor") || t.name.StartsWith("SM_SwitchPanel"))
                     && t.position.x < -4.9f && t.position.x > -9.2f && t.position.z > -3.4f && t.position.z < 4.8f)
            .ToList();
        foreach (var t in intruders)
        {
            sb.AppendLine("清理店内残留: " + t.name + " @ " + t.position);
            Object.DestroyImmediate(t.gameObject);
        }

        // 2. 自建面板：底板 + 按钮（按钮沿用便利店同款件）
        var srcBtn = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(t => t.name == "SM_SwitchPanel_Btn01");
        if (srcBtn == null) { sb.AppendLine("[错误] 找不到样板按钮"); }

        var panel = new GameObject("CAFE_SwitchPanel");
        panel.transform.position = new Vector3(-6.28f, 1.10f, -3.075f);
        panel.transform.rotation = Quaternion.identity;

        var switchMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Store/Materials/M_Env_Switch.mat");
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plate.name = "CAFE_SwitchPlate";
        plate.transform.SetParent(panel.transform, false);
        plate.transform.localPosition = new Vector3(0f, 0f, 0.006f);
        plate.transform.localScale = new Vector3(0.14f, 0.20f, 0.012f);
        var plateR = plate.GetComponent<Renderer>();
        if (switchMat != null) plateR.sharedMaterial = switchMat;
        var plateCol = plate.GetComponent<BoxCollider>();
        if (plateCol != null) Object.DestroyImmediate(plateCol);

        if (srcBtn != null)
        {
            var btn = Object.Instantiate(srcBtn.gameObject, panel.transform);
            btn.name = "CAFE_SwitchBtn";
            btn.transform.localPosition = new Vector3(0f, 0f, 0.020f);
            btn.transform.localRotation = Quaternion.identity;
            btn.transform.localScale = new Vector3(1.15f, 1.15f, 1.0f);

            var r = btn.GetComponent<Renderer>();
            if (r != null && switchMat != null) r.sharedMaterial = switchMat;

            var comp = btn.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "LightSwitch");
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
                var amb = so.FindProperty("affectAmbient"); if (amb != null) amb.boolValue = false;
                var st = so.FindProperty("startOn"); if (st != null) st.boolValue = true;

                var emiss = so.FindProperty("emissive");
                if (emiss != null && root != null)
                {
                    var shades = root.GetComponentsInChildren<Renderer>(true)
                        .Where(x => x.name.Contains("LampShade") || x.name.Contains("SconceBody")
                                 || x.name.Contains("RWallLamp") || x.name.Contains("Downlight")).ToArray();
                    emiss.arraySize = shades.Length;
                    for (int i = 0; i < shades.Length; i++)
                        emiss.GetArrayElementAtIndex(i).objectReferenceValue = shades[i];
                }
                var signs = so.FindProperty("signs");
                if (signs != null && root != null)
                {
                    var signR = root.GetComponentsInChildren<Renderer>(true).Where(x => x.name == "SM_Cafe_Sign").ToArray();
                    signs.arraySize = signR.Length;
                    for (int i = 0; i < signR.Length; i++)
                        signs.GetArrayElementAtIndex(i).objectReferenceValue = signR[i];
                }
                so.ApplyModifiedProperties();
                sb.AppendLine($"面板+按钮已建，灯 {lights.Length} 盏");
            }
            else sb.AppendLine("[警告] 按钮上没有 LightSwitch");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_v15_01_店内开灯", new Vector3(-7.05f, 1.60f,  -2.55f), new Vector3(-7.05f, 1.30f,  2.60f), 62f),
            ("cafe_v15_02_开关",     new Vector3(-6.45f, 1.18f,  -2.35f), new Vector3(-6.28f, 1.10f, -3.06f), 38f),
            ("cafe_v15_03_门内视角", new Vector3(-7.20f, 1.62f,  -2.95f), new Vector3(-6.40f, 1.15f, -3.05f), 58f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);

        File.WriteAllText(Path.Combine(Dir, "cafe_build_v15.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam15");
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
