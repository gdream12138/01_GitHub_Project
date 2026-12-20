// XR 状态诊断（编辑模式）：把交互 / 传送相关的对象与组件状态全部 dump 出来
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Unity.XR.CoreUtils;

[InitializeOnLoad]
public static class XRDiag
{
    const string Marker = "Assets/Store/.xr_diag_v1";
    const string LogPath = @"D:\CS423期末项目资源\06_Preview\xr_diag.txt";

    static XRDiag() { EditorApplication.delayCall += TryRun; }

    static void TryRun()
    {
        if (File.Exists(Marker)) return;
        File.WriteAllText(Marker, "run");
        var sb = new StringBuilder();
        try
        {
            sb.AppendLine("场景: " + EditorSceneManager.GetActiveScene().path);
            sb.AppendLine("Play 中: " + EditorApplication.isPlaying);

            var managers = Object.FindObjectsByType<XRInteractionManager>(FindObjectsSortMode.None);
            sb.AppendLine($"\n[XRInteractionManager] {managers.Length}");
            foreach (var m in managers)
                sb.AppendLine($"  {m.name} active={m.gameObject.activeInHierarchy} enabled={m.enabled} scene={m.gameObject.scene.name}");

            var origins = Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None);
            sb.AppendLine($"\n[XROrigin] {origins.Length}");
            foreach (var o in origins)
                sb.AppendLine($"  {o.name} active={o.gameObject.activeInHierarchy} enabled={o.enabled} " +
                              $"camera={(o.Camera != null ? o.Camera.name : "null")} " +
                              $"camPos={(o.Camera != null ? o.Camera.transform.position.ToString() : "-")} " +
                              $"trackingOrigin={o.RequestedTrackingOriginMode}");

            var interactors = Object.FindObjectsByType<XRBaseInteractor>(FindObjectsSortMode.None);
            sb.AppendLine($"\n[Interactors] {interactors.Length}");
            foreach (var it in interactors)
                sb.AppendLine($"  {it.GetType().Name} '{it.name}' active={it.gameObject.activeInHierarchy} enabled={it.enabled} " +
                              $"manager={(it.interactionManager != null ? it.interactionManager.name : "NULL")} " +
                              $"enableInput={((it as UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor) != null)}");

            var locoSystems = Object.FindObjectsByType<LocomotionSystem>(FindObjectsSortMode.None);
            sb.AppendLine($"\n[LocomotionSystem] {locoSystems.Length}");
            foreach (var l in locoSystems)
                sb.AppendLine($"  {l.name} active={l.gameObject.activeInHierarchy} enabled={l.enabled}");

            var provs = Object.FindObjectsByType<TeleportationProvider>(FindObjectsSortMode.None);
            sb.AppendLine($"\n[TeleportationProvider] {provs.Length}");
            foreach (var p in provs)
                sb.AppendLine($"  {p.name} active={p.gameObject.activeInHierarchy} enabled={p.enabled} " +
                              $"system={(p.system != null ? p.system.name : "NULL")}");

            var areas = Object.FindObjectsByType<TeleportationArea>(FindObjectsSortMode.None);
            sb.AppendLine($"\n[TeleportationArea] {areas.Length}");
            foreach (var a in areas)
                sb.AppendLine($"  {a.name} active={a.gameObject.activeInHierarchy} enabled={a.enabled} " +
                              $"interactionManager={(a.interactionManager != null ? a.interactionManager.name : "NULL")} " +
                              $"colliders={(a.colliders != null ? a.colliders.Count : -1)}");

            var cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            sb.AppendLine($"\n[Camera] {cams.Length}");
            foreach (var c in cams)
                sb.AppendLine($"  {c.name} active={c.gameObject.activeInHierarchy} enabled={c.enabled} " +
                              $"tag={c.tag} depth={c.depth} pos={c.transform.position} fov={c.fieldOfView}");

            // 自定义脚本
            foreach (var typeName in new[] { "DeviceSimLocomotionOff", "PlayerInputRouter", "KeyboardWalk", "HandRayVisual" })
            {
                var t = System.AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } })
                    .FirstOrDefault(x => x.Name == typeName);
                if (t == null) { sb.AppendLine($"\n[{typeName}] 类型不存在"); continue; }
                var objs = Object.FindObjectsByType(t, FindObjectsSortMode.None);
                sb.AppendLine($"\n[{typeName}] {objs.Length}");
                foreach (var o in objs)
                {
                    var comp = (Component)o;
                    sb.AppendLine($"  {comp.name} active={comp.gameObject.activeInHierarchy} " +
                                  $"enabled={(comp as Behaviour)?.enabled}");
                }
            }

            // XR Device Simulator prefab instance 是否激活
            var sim = GameObject.Find("XR Device Simulator");
            sb.AppendLine($"\n[XR Device Simulator] {(sim != null ? "存在 active=" + sim.activeInHierarchy : "不存在")}");
        }
        catch (System.Exception e)
        {
            sb.AppendLine("FAILED: " + e);
        }
        File.WriteAllText(LogPath, sb.ToString());
        Debug.Log("[XRDiag] 已写出 " + LogPath);
    }
}
