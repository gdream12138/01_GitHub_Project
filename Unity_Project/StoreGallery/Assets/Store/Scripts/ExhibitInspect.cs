// CS423 便利店 —— 展品「自由旋转查看」
// 挂在可查看的摆件上（机甲、死侍手办）。抓起后可原地自由转动：
//   鼠标右键拖动 / 方向键 ←→↑↓ / 手柄右摇杆
//
// 结构约定（由 ExhibitInteractBuild 在场景里搭好）：
//   PROP_xxx (XRGrabInteractable + BoxCollider)   ← 由 XRI 控制位置/朝向
//     ├─ SpinRoot                                 ← 本脚本只转这一层
//     │    └─ 所有网格子物体
//     └─ InspectPivot                             ← 抓取枢轴，让物件以自身中心跟手
// 这样旋转和 XRI 的跟手逻辑互不干涉。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DefaultExecutionOrder(900)]
public class ExhibitInspect : MonoBehaviour
{
    [Header("旋转速度")]
    public float keySpeed = 170f;     // 方向键 / 摇杆：度每秒
    public float dragSpeed = 0.45f;   // 鼠标右键拖拽：度每像素

    XRGrabInteractable grab;
    Transform spinRoot;
    bool held;
    float yaw, pitch;
    InputAction stick;

    public bool IsHeld => held;
    public float CurrentYaw => yaw;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        if (grab == null)
        {
            Debug.LogWarning("[EXHIBIT] " + name + " 没有 XRGrabInteractable，ExhibitInspect 停用");
            enabled = false;
            return;
        }

        spinRoot = transform.Find("SpinRoot");
        if (spinRoot == null) spinRoot = BuildSpinRoot();
        if (spinRoot == null)
            Debug.LogWarning("[EXHIBIT] " + name + " 没有可旋转的网格子物体");

        var pivot = transform.Find("InspectPivot");
        if (pivot != null) grab.attachTransform = pivot;

        stick = new InputAction("ExhibitInspectStick", InputActionType.Value);
        stick.AddBinding("<XRController>{RightHand}/primary2DAxis");
        stick.AddBinding("<XRController>{LeftHand}/primary2DAxis");
        stick.Enable();

        grab.selectEntered.AddListener(_ => held = true);
        grab.selectExited.AddListener(_ => ResetSpin());
    }

    void OnDestroy()
    {
        if (stick != null) { stick.Disable(); stick.Dispose(); }
    }

    // 兜底：如果场景里没搭 SpinRoot，就在运行时补一层（视觉不跳）
    Transform BuildSpinRoot()
    {
        var kids = new List<Transform>();
        foreach (Transform c in transform)
        {
            if (c.name == "SpinRoot" || c.name == "InspectPivot") continue;
            kids.Add(c);
        }
        if (kids.Count == 0) return null;

        var sr = new GameObject("SpinRoot");
        sr.transform.SetParent(transform, false);
        Vector3 center = BoundsCenterLocal();
        sr.transform.localPosition = center;
        sr.transform.localRotation = Quaternion.identity;
        sr.transform.localScale = Vector3.one;

        foreach (var k in kids) k.SetParent(sr.transform, true);   // 保持世界变换
        return sr.transform;
    }

    Vector3 BoundsCenterLocal()
    {
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return Vector3.zero;
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return transform.InverseTransformPoint(b.center);
    }

    void ResetSpin()
    {
        held = false;
        yaw = 0f;
        pitch = 0f;
        if (spinRoot != null) spinRoot.localRotation = Quaternion.identity;
    }

    // 供自动化测试 / 其他脚本调用
    public void SpinBy(float dYaw, float dPitch)
    {
        yaw += dYaw;
        pitch = Mathf.Clamp(pitch + dPitch, -89f, 89f);
        Apply();
    }

    void Apply()
    {
        if (spinRoot != null) spinRoot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void LateUpdate()
    {
        if (!held || spinRoot == null) return;

        Vector2 input = Vector2.zero;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed) input.x -= 1f;
            if (kb.rightArrowKey.isPressed) input.x += 1f;
            if (kb.downArrowKey.isPressed) input.y -= 1f;
            if (kb.upArrowKey.isPressed) input.y += 1f;
        }

        if (stick != null)
        {
            var s = stick.ReadValue<Vector2>();
            if (s.sqrMagnitude > 0.05f) input += s;
        }

        if (input != Vector2.zero)
        {
            yaw += input.x * keySpeed * Time.deltaTime;
            pitch = Mathf.Clamp(pitch - input.y * keySpeed * Time.deltaTime, -89f, 89f);
            Apply();
        }

        var m = Mouse.current;
        if (m != null && m.rightButton.isPressed)
        {
            var d = m.delta.ReadValue();
            yaw += d.x * dragSpeed;
            pitch = Mathf.Clamp(pitch + d.y * dragSpeed, -89f, 89f);
            Apply();
        }
    }
}