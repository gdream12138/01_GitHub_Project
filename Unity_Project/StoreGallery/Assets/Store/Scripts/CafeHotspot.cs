// CS423 咖啡店 —— 交互热区
// 挂在每个可点的小碰撞体上，点击后统一交给 CafeOrderSystem 处理
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public enum CafeHotspotKind { MenuItem, Confirm, Pay, Pickup, Seat }

public class CafeHotspot : MonoBehaviour
{
    public CafeHotspotKind kind = CafeHotspotKind.MenuItem;
    public int index;

    XRSimpleInteractable simple;
    static float lastTime = -10f;

    void Awake()
    {
        simple = GetComponent<XRSimpleInteractable>();
        if (simple != null) simple.selectEntered.AddListener(OnSelect);
    }

    void OnDestroy()
    {
        if (simple != null) simple.selectEntered.RemoveListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args)
    {
        // 一次点击可能被两个交互器同时选中，做个节流
        if (Time.unscaledTime - lastTime < 0.2f) return;
        lastTime = Time.unscaledTime;
        if (CafeOrderSystem.Instance != null)
            CafeOrderSystem.Instance.OnHotspot(kind, index);
    }
}
