using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// CS423 融合工程 —— 传送门（走进判定盒即切换场景）
// 不用物理触发器：CharacterController 对静态 trigger 的 OnTriggerEnter 在我们的
// rig 上实测不触发（2026-12-10 冒烟测试）。改成每帧做一次数学包含判定，
// 只读 XR Origin 根节点位置，所以键鼠走动 / 摇杆移动都能命中。
[DisallowMultipleComponent]
public class PortalDoor : MonoBehaviour
{
    [Header("目标")]
    public string targetScene = "SampleScene";
    public Vector3 spawnPos;
    public Vector3 spawnEuler;

    [Header("判定盒（本地坐标，底面贴地，Y 向上）")]
    public Vector3 size = new Vector3(3.2f, 2.6f, 0.7f);
    public float chestOffset = 0.9f;      // 用胸口高度点去判，避免脚底擦边

    [Header("防抖")]
    public float startSuppress = 1.5f;    // 场景刚加载时的静默时间

    [Header("调试")]
    public bool debugLog = true;

    bool busy;
    float suppressUntil;
    float nextDebug;
    Transform rig;

    void Start()
    {
        suppressUntil = Time.time + startSuppress;
        PortalFader.Ensure();
        if (debugLog)
            Debug.Log("[CS423][portal] " + name + " 就绪 pos=" + transform.position.ToString("F2") +
                      " size=" + size.ToString("F2") + " t=" + Time.time.ToString("F2"));
    }

    void Update()
    {
        if (busy) { return; }

        if (rig == null) rig = ResolveRig();

        if (debugLog && Time.time >= nextDebug)
        {
            nextDebug = Time.time + 1f;
            string rigInfo = rig != null
                ? (rig.name + " pos=" + rig.position.ToString("F2") +
                   " local=" + transform.InverseTransformPoint(rig.position + Vector3.up * chestOffset).ToString("F2"))
                : "rig=null";
            Debug.Log("[CS423][portal] " + name + " t=" + Time.time.ToString("F2") + " " + rigInfo);
        }

        if (Time.time < suppressUntil || rig == null) return;

        Vector3 p = rig.position + Vector3.up * chestOffset;
        Vector3 local = transform.InverseTransformPoint(p);
        Vector3 half = size * 0.5f;
        Vector3 center = new Vector3(0f, size.y * 0.5f, 0f);

        if (Mathf.Abs(local.x - center.x) <= half.x &&
            Mathf.Abs(local.y - center.y) <= half.y &&
            Mathf.Abs(local.z - center.z) <= half.z)
        {
            StartCoroutine(Transition());
        }
    }

    static Transform ResolveRig()
    {
        var kw = FindAnyObjectByType<KeyboardWalk>();
        if (kw != null) return kw.transform;

        var cc = FindAnyObjectByType<CharacterController>();
        if (cc != null) return cc.transform;

        var go = GameObject.Find("XR Origin (XR Rig)");
        return go != null ? go.transform : null;
    }

    IEnumerator Transition()
    {
        busy = true;
        Debug.Log("[CS423][portal] " + name + " 命中！→ " + targetScene);
        var fader = PortalFader.Ensure();
        yield return fader.FadeOut(0.35f);

        PortalBridge.Set(targetScene, spawnPos, Quaternion.Euler(spawnEuler));
        Debug.Log("[CS423] 传送门：" + name + " → " + targetScene + " 落点 " + spawnPos.ToString("F2"));
        SceneManager.LoadScene(targetScene);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.25f);
        Gizmos.DrawCube(new Vector3(0f, size.y * 0.5f, 0f), size);
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 1f);
        Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);
    }
}
