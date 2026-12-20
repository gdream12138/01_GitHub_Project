// 一次性：外墙色调并入街道墙色（v18）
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
public static class CafeBuildV18
{
    const string Marker = "Assets/Store/.cafe_build_v18";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string MatDir = "Assets/Store/Materials/Cafe";

    static CafeBuildV18() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v18"); }
        catch (System.Exception e) { File.WriteAllText(Path.Combine(Dir, "cafe_v18_error.txt"), e.ToString()); Log(e); }
    }

    static void Log(System.Exception e) { Debug.LogError("[CAFE-V18] " + e); }

    static void Run()
    {
        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");

        // 外墙并回街道墙色（M_Block_Wall: 0.50/0.48/0.45）
        var facade = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Cafe_Facade.mat");
        if (facade != null)
        {
            facade.SetColor("_BaseColor", new Color(.505f, .482f, .442f, 1f));
            facade.SetFloat("_Smoothness", .22f);
            facade.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(facade);
            sb.AppendLine("M_Cafe_Facade -> 街道墙色 0.505/0.482/0.442");
        }
        var cornice = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Cafe_Cornice.mat");
        if (cornice != null) { cornice.SetColor("_BaseColor", new Color(.60f, .575f, .535f, 1f)); EditorUtility.SetDirty(cornice); }
        var baseStone = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Cafe_BaseStone.mat");
        if (baseStone != null) { baseStone.SetColor("_BaseColor", new Color(.28f, .265f, .245f, 1f)); EditorUtility.SetDirty(baseStone); }
        AssetDatabase.SaveAssets();

        // 缝墙也并回原墙材质
        var seal = GameObject.Find("Store_Street_Set/SM_Block_SeamWall_Cafe");
        var blockMat = AssetDatabase.FindAssets("M_Block_Wall t:Material")
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.StartsWith(MatDir))
            .Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault();
        if (seal != null && blockMat != null) { seal.GetComponent<Renderer>().sharedMaterial = blockMat; sb.AppendLine("缝墙 -> M_Block_Wall"); }

        // 两店之间那块大暗板是什么
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                 .Where(r => r.bounds.min.x > -5.3f && r.bounds.max.x < -3.6f && r.bounds.min.y > 1.0f)
                 .OrderBy(r => r.bounds.min.x))
        {
            var b = r.bounds;
            sb.AppendLine($"  间隙件 {r.name,-26} x {b.min.x:F2}..{b.max.x:F2} y {b.min.y:F2}..{b.max.y:F2} 材质={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_final_u_09_街道两店", new Vector3(-4.20f, 2.10f, -14.00f), new Vector3(-3.60f, 1.60f, -3.20f), 42f),
            ("cafe_final_u_10_门面正看", new Vector3(-7.05f, 1.80f, -10.60f), new Vector3(-7.05f, 1.45f, -3.15f), 45f),
        };
        foreach (var s in shots) Shot(sb, s.name, s.pos, s.look, s.fov);
        File.WriteAllText(Path.Combine(Dir, "cafe_build_v18.txt"), sb.ToString());
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__CafeShotCam18");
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
