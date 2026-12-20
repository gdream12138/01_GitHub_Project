using UnityEngine;
using UnityEngine.SceneManagement;

// CS423 融合工程 —— 传送门落点应用
// 每个场景放一个。场景加载后如果有待处理的传送请求，就把 rig 摆到目标落点，
// 否则保持场景自己的出生点不动。
public class PortalArrival : MonoBehaviour
{
    void Start()
    {
        if (!PortalBridge.HasPending) return;

        // 落的场景和请求不一致就忽略（比如中途手动切了场景）
        if (!string.IsNullOrEmpty(PortalBridge.PendingScene) &&
            PortalBridge.PendingScene != SceneManager.GetActiveScene().name)
        {
            PortalBridge.Clear();
            return;
        }

        var rig = FindRig();
        if (rig == null)
        {
            Debug.LogWarning("[CS423] 传送门落点：找不到 XR rig，落点未应用");
            PortalBridge.Clear();
            return;
        }

        var cc = rig.GetComponent<CharacterController>();
        if (cc == null) cc = rig.GetComponentInChildren<CharacterController>();

        if (cc != null) cc.enabled = false;         // 关掉 CC 才能直接改位置，不然会被它拉回去
        rig.transform.position = PortalBridge.SpawnPos;
        rig.transform.rotation = PortalBridge.SpawnRot;
        if (cc != null) cc.enabled = true;

        Debug.Log("[CS423] 传送门落点已应用：" + PortalBridge.SpawnPos.ToString("F2") +
                  " 朝向 " + PortalBridge.SpawnRot.eulerAngles.ToString("F1"));
        PortalBridge.Clear();
    }

    static Transform FindRig()
    {
        var kw = FindFirstObjectByType<KeyboardWalk>();
        if (kw != null) return kw.transform;

        var go = GameObject.Find("XR Origin (XR Rig)");
        return go != null ? go.transform : null;
    }
}
