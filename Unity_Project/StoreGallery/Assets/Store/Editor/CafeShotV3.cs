// 一次性：咖啡店取景截图 + 立面分段核对
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CafeShotV3
{
    const string Marker = "Assets/Store/.cafe_shot_v3";
    const string ScenePath = "Assets/Store/Scenes/Store.unity";
    const string Dir = @"D:\CS423期末项目资源\06_Preview";

    static CafeShotV3() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += TryRun; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != ScenePath) return;

        var sb = new StringBuilder();
        var root = GameObject.Find("CAFE_Root");
        if (root != null)
        {
            sb.AppendLine("== 咖啡店立面墙段 ==");
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)
                     .Where(r => r.name.StartsWith("SM_SelfWall_Cafe")).OrderBy(r => r.bounds.min.x))
            {
                var b = r.bounds;
                sb.AppendLine($"  {r.name,-32} X {b.min.x:F2}..{b.max.x:F2}  Y {b.min.y:F2}..{b.max.y:F2}  Z {b.min.z:F2}..{b.max.z:F2}");
            }
            sb.AppendLine("\n== 立面其他件（门/窗/招牌） ==");
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)
                     .Where(r => r.name.StartsWith("SM_Cafe_Door") || r.name.StartsWith("SM_Cafe_Win")
                              || r.name.StartsWith("SM_Cafe_Awning") || r.name.StartsWith("SM_Cafe_Sign")).OrderBy(r => r.bounds.min.x))
            {
                var b = r.bounds;
                sb.AppendLine($"  {r.name,-32} X {b.min.x:F2}..{b.max.x:F2}  Y {b.min.y:F2}..{b.max.y:F2}  Z {b.min.z:F2}..{b.max.z:F2}  材质={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}");
            }
        }

        Directory.CreateDirectory(Dir);
        var shots = new (string name, Vector3 pos, Vector3 look, float fov)[] {
            ("cafe_u3_01_街道正视", new Vector3(-7.05f, 1.75f, -12.50f), new Vector3(-7.05f, 1.55f, -3.15f), 50f),
            ("cafe_u3_02_门口正视", new Vector3(-7.05f, 1.60f,  -6.20f), new Vector3(-7.05f, 1.50f, -3.15f), 55f),
            ("cafe_u3_03_店内纵深", new Vector3(-7.05f, 1.60f,  -2.95f), new Vector3(-7.05f, 1.35f,  2.40f), 65f),
            ("cafe_u3_04_鸟瞰",     new Vector3(-7.00f, 14.00f, -9.00f), new Vector3(-7.00f, 0.00f,  0.50f), 42f),
        };

        var camGo = new GameObject("TMP_CafeCam3");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.13f, 0.18f);
        var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        foreach (var s in shots)
        {
            cam.fieldOfView = s.fov;
            camGo.transform.position = s.pos;
            camGo.transform.LookAt(s.look, Vector3.up);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Dir, s.name + ".png"), tex.EncodeToPNG());
            sb.AppendLine("shot -> " + s.name);
        }
        Object.DestroyImmediate(camGo);
        File.WriteAllText(Path.Combine(Dir, "cafe_shot_v3.txt"), sb.ToString());
        File.WriteAllText(Marker, "v3");
        Debug.Log("[CAFE-SHOT3] done");
    }
}
