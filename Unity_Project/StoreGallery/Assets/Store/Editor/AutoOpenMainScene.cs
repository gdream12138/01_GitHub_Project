// CS423 —— 打开工程时自动进入主场景（便利店 + 咖啡店 + 街景）。
// 背景：别人从仓库克隆/下载工程后第一次打开，编辑器默认停在一个未保存的空场景（模板场景）上，
// 需要手动去 Project 窗口里找 Store.unity。本脚本在编辑器启动完成时检查：
// 若当前还停在未保存的空场景，就自动打开 Assets/Store/Scenes/Store.unity。
// 规则：
//   - 每次编辑器会话只尝试一次（SessionState 记录，进入 Play 模式触发的域重载不会重复执行）；
//   - 当前已经打开任意已保存场景（例如画廊 SampleScene，或上次退出前停留的场景）时不干预；
//   - 批量模式（-batchmode）与编译/导入/播放切换期间不执行。
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class AutoOpenMainScene
{
    const string MainScenePath = "Assets/Store/Scenes/Store.unity";
    const string SessionKey = "CS423.AutoOpenMainScene.Done";

    static AutoOpenMainScene()
    {
        if (SessionState.GetBool(SessionKey, false)) return;
        if (Application.isBatchMode) return;
        EditorApplication.update += WaitForEditor;
    }

    static void WaitForEditor()
    {
        if (SessionState.GetBool(SessionKey, false))
        {
            EditorApplication.update -= WaitForEditor;
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.timeSinceStartup < 1.0) return;

        EditorApplication.update -= WaitForEditor;
        SessionState.SetBool(SessionKey, true);

        Scene active = SceneManager.GetActiveScene();
        // 只有停在未保存的空场景（新工程首次打开时的默认场景）才自动跳转
        if (!string.IsNullOrEmpty(active.path)) return;
        if (!File.Exists(MainScenePath)) return;

        EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        Debug.Log("[CS423] Opened main scene automatically: " + MainScenePath);
    }
}