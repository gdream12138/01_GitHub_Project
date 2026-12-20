// CS423 便利店 —— 展品旋转效果验收图（编辑模式，不进 Play）
// 直接改 SpinRoot 的 localRotation 拍照，拍完还原，不保存场景
// marker: Assets/Store/.exhibit_shot_v1
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class ExhibitShot
{
    const string Dir = @"D:\CS423期末项目资源\06_Preview";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Marker = "Assets/Store/.exhibit_shot_v1";

    static ExhibitShot() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += TryRun; return; }
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath) { EditorApplication.delayCall += TryRun; return; }

        var dp = GameObject.Find("PROP_Deadpool_Ornament");
        var mech = GameObject.Find("PROP_Mech_Ornament");

        if (dp != null)
        {
            var sr = dp.transform.Find("SpinRoot");
            ShootOne("exhibit_03_死侍_正面", sr, 0f, 0f,
                new Vector3(-2.70f, 1.16f, -1.46f), new Vector3(-2.78f, 1.06f, -0.99f), 34f);
            ShootOne("exhibit_04_死侍_转90", sr, 90f, 0f,
                new Vector3(-2.70f, 1.16f, -1.46f), new Vector3(-2.78f, 1.06f, -0.99f), 34f);
            ShootOne("exhibit_05_死侍_转180", sr, 180f, 0f,
                new Vector3(-2.70f, 1.16f, -1.46f), new Vector3(-2.78f, 1.06f, -0.99f), 34f);
            if (sr != null) sr.localRotation = Quaternion.identity;
        }

        if (mech != null)
        {
            var sr = mech.transform.Find("SpinRoot");
            ShootOne("exhibit_06_机甲_正面", sr, 0f, 0f,
                new Vector3(-2.32f, 1.30f, -0.62f), new Vector3(-2.57f, 1.08f, -0.77f), 36f);
            ShootOne("exhibit_07_机甲_转120", sr, 120f, 0f,
                new Vector3(-2.32f, 1.30f, -0.62f), new Vector3(-2.57f, 1.08f, -0.77f), 36f);
            ShootOne("exhibit_08_机甲_俯视30", sr, 200f, -28f,
                new Vector3(-2.32f, 1.32f, -0.62f), new Vector3(-2.57f, 1.08f, -0.77f), 36f);
            if (sr != null) sr.localRotation = Quaternion.identity;
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        File.WriteAllText(Path.Combine(Dir, "exhibit_shot.txt"), "done");
        File.WriteAllText(Marker, "v1");
        Debug.Log("[EXHIBIT] 验收图完成");
    }

    static void ShootOne(string name, Transform spin, float yaw, float pitch,
                         Vector3 camPos, Vector3 look, float fov)
    {
        if (spin != null) spin.localRotation = Quaternion.Euler(pitch, yaw, 0f);

        var go = new GameObject("__ExShotCam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = camPos;
        cam.transform.rotation = Quaternion.LookRotation((look - camPos).normalized, Vector3.up);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 120f;
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.renderType = CameraRenderType.Base;

        int W = 1000, H = 1000;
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
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
        if (spin != null) spin.localRotation = Quaternion.identity;
        Debug.Log("[EXHIBIT] shot " + name);
    }
}