// CS423 便利店 —— 点一下切换：门 / 柜门的开合
// 挂在可交互的门扇上，手柄射线点一次开、再点一次关
// 双扇门用 linked 互相同步：点任意一扇，两扇一起开/关
// 注意：一次点击有时会被两个交互器同时选中（射线 + 近身），所以做了节流，
//       一次点击只算一次，否则会"开了又立刻关上"
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class TogglePivot : MonoBehaviour
{
    [Tooltip("绕哪个 Transform 转（默认就是自己）")]
    public Transform pivot;

    [Tooltip("打开状态相对初始姿态再转多少度")]
    public Vector3 openEuler = new Vector3(0f, -95f, 0f);

    [Tooltip("转动速度")]
    public float speed = 7f;

    [Tooltip("一开始就是打开状态")]
    public bool startOpen = false;

    [Tooltip("联动的其他门扇（双开门互相同步）")]
    public TogglePivot[] linked;

    static float lastSelectTime = -10f;   // 全局节流

    bool open;
    Quaternion closedRot;
    Quaternion openRot;
    XRSimpleInteractable simple;

    void Awake()
    {
        if (pivot == null) pivot = transform;
        closedRot = pivot.localRotation;
        openRot = closedRot * Quaternion.Euler(openEuler);
        open = startOpen;

        simple = GetComponent<XRSimpleInteractable>();
        if (simple != null) simple.selectEntered.AddListener(OnSelect);
    }

    void OnDestroy()
    {
        if (simple != null) simple.selectEntered.RemoveListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args)
    {
        if (Time.unscaledTime - lastSelectTime < 0.25f) return;
        lastSelectTime = Time.unscaledTime;
        Toggle();
    }

    public void Toggle() { SetOpen(!open); }

    public void SetOpen(bool value)
    {
        if (open == value) return;
        open = value;
        if (linked != null)
            foreach (var l in linked)
                if (l != null) l.SetOpen(value);
    }

    void Update()
    {
        var target = open ? openRot : closedRot;
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, target, Time.deltaTime * speed);
    }
}
