// 修复招牌文字位置：重新实例化并保留 FBX 自带 transform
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
public static class SignBuild2
{
    const string Marker = "Assets/Store/.sign_build_v2";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string FbxPath = "Assets/Store/Models/Sign/SM_Facade_SignText.fbx";
    const string MatPath = "Assets/Store/Materials/M_Facade_SignText.mat";
    const string Report = @"D:\CS423期末项目资源\06_Preview\sign_unity2.txt";
    const string PreviewDir = @"D:\CS423期末项目资源\06_Preview";

    static SignBuild2() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;
        try { Run(); File.WriteAllText(Marker, "v2"); }
        catch (System.Exception e) { File.WriteAllText(Report, "FAILED\n" + e); Debug.LogError("[SIGN2] 失败: " + e); }
    }

    static void Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();

        var old = GameObject.Find("SM_Facade_SignText");
        if (old != null) { Object.DestroyImmediate(old); sb.AppendLine("已删除旧的错误实例"); }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = "SM_Facade_SignText";
        sb.AppendLine($"FBX 自带 transform: pos={inst.transform.position:F3} rot={inst.transform.eulerAngles:F2} scale={inst.transform.localScale:F3}");

        var rs = inst.GetComponentsInChildren<Renderer>(true);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        foreach (var r in rs) r.sharedMaterial = mat;
        var b = rs.Length > 0 ? rs[0].bounds : new Bounds();
        sb.AppendLine($"文字 bounds center={b.center:F3} size={b.size:F3}");

        var sign = GameObject.Find("SM_Facade_Sign");
        if (sign != null)
        {
            var sb2 = sign.GetComponent<Renderer>().bounds;
            sb.AppendLine($"招牌 bounds center={sb2.center:F3} size={sb2.size:F3}");
            sb.AppendLine($"字与招牌中心偏差: {b.center - sb2.center:F3}");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        sb.AppendLine("场景已保存");

        if (sign != null)
        {
            var sb2 = sign.GetComponent<Renderer>().bounds;
            Shot(sb, "sign_unity_04_开灯", sb2.center + new Vector3(0f, -0.3f, -8.5f), sb2.center, 40f);
            Shot(sb, "sign_unity_05_门口", sb2.center + new Vector3(0f, -1.0f, -2.4f), sb2.center, 32f);
        }

        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[SIGN2]\n" + sb);
    }

    static void Shot(StringBuilder sb, string name, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("__SignCam2");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 300f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderType = CameraRenderType.Base;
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
        File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        sb.AppendLine("shot " + name);
    }
}
