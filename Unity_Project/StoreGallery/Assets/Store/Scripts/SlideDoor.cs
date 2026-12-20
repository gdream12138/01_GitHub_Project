// CS423 便利店 —— 推拉门：点一下滑开、再点滑回
// 冷柜是双层推拉：外层扇在外轨、内层扇在内轨。两扇各自滑向对方的位置，
// 于是"点左扇 → 左半边敞开""点右扇 → 右半边敞开"，两个门各管一半。
// 两扇互斥：开一扇时先把另一扇关回去，保证任何时刻总有一侧是真正敞开的，
// 不会出现两扇交错同时盖住柜口的情况。
// 一次点击有时会被两个交互器同时选中，所以做 0.25 秒全局节流，避免开了又关。
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class SlideDoor : MonoBehaviour
{
    [Tooltip("打开时相对初始位置的位移（父物体局部坐标）")]
    public Vector3 openLocalOffset = new Vector3(-1.47f, 0f, 0f);

    [Tooltip("滑动速度")]
    public float speed = 5f;

    [Tooltip("同组的另一扇：开这一扇时会先把另一扇关回去（互斥），保证总有一侧敞着")]
    public SlideDoor[] linked;

    static float lastSelectTime = -10f;

    bool open;
    Vector3 closedPos;
    Vector3 openPos;
    XRSimpleInteractable simple;

    void Awake()
    {
        closedPos = transform.localPosition;
        openPos = closedPos + openLocalOffset;
        simple = GetComponent<XRSimpleInteractable>();
        if (simple != null) simple.selectEntered.AddListener(OnSelect);
    }

    void OnDestroy()
    {
        if (simple != null) simple.selectEntered.RemoveListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args)
    {
        // 留痕：方便确认"点右边那扇到底有没有被选中"
        Debug.Log("[CS423] 推拉门被点：" + name + "（点击前 " + (open ? "开" : "关") + "）");
        if (Time.unscaledTime - lastSelectTime < 0.25f)
        {
            Debug.Log("[CS423] 推拉门点击被 0.25 秒节流忽略：" + name);
            return;
        }
        lastSelectTime = Time.unscaledTime;
        Toggle();
    }

    public void Toggle()
    {
        if (open) SetOpen(false);
        else OpenExclusive();
    }

    // 开自己之前，先把同组另一扇关回去
    void OpenExclusive()
    {
        if (linked != null)
        {
            foreach (var o in linked)
            {
                if (o != null && o != this) o.SetOpen(false);
            }
        }
        SetOpen(true);
    }

    public void SetOpen(bool value)
    {
        if (open == value) return;
        open = value;
    }

    void Update()
    {
        var target = open ? openPos : closedPos;
        transform.localPosition = Vector3.Lerp(transform.localPosition, target, Time.deltaTime * speed);
    }
}
