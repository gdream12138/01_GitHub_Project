using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// CS423 融合工程 —— 画廊键鼠操作（已与便利店统一键位）
//   抓取/放下：G（点按式，由 GrabToggle 统一处理，两个场景同一套）
//   F = 放入背包      I = 开关背包
//   T = 端详当前画作（把画端到面前看细节，再按 T 放下）—— 临时占位键，后续可换
public class KeyboardPaintingControls : MonoBehaviour
{
    public PaintingHover hover;
    public float holdDistance = 1.5f;

    PaintingItem held;   // 仅用于 T 端详状态

    void Update()
    {
        if (hover == null) hover = GetComponent<PaintingHover>();
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.fKey.wasPressedThisFrame) StoreToBag();
        if (kb.iKey.wasPressedThisFrame) ToggleBag();
        if (kb.tKey.wasPressedThisFrame) ToggleInspect();
    }

    void LateUpdate()
    {
        if (held == null) return;
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 target = cam.transform.position + cam.transform.forward * holdDistance + Vector3.down * 0.06f;
        held.transform.position = Vector3.Lerp(held.transform.position, target, Time.deltaTime * 12f);
        held.transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
        if (held.label != null && !held.label.gameObject.activeSelf) held.ShowLabel(true);
    }

    // 当前操作对象：正被抓着的画优先，否则是准星指着的画
    PaintingItem Current()
    {
        var all = Object.FindObjectsByType<PaintingItem>(FindObjectsSortMode.None);
        foreach (var p in all) if (p != null && p.IsSelected) return p;
        return hover != null ? hover.Current : null;
    }

    void StoreToBag()
    {
        var p = Current();
        if (p == null) return;

        p.MarkStored();                       // 先标记，避免退出选择时触发归位
        ExitSelect(p);
        held = null;

        var gbp = GalleryBackpack.Instance;   // 画廊现役背包
        if (gbp != null) { gbp.Add(p); return; }

        var bp = Backpack.Instance;
        if (bp != null) bp.ForceStore(p);
        else p.Store();
    }

    void PutBack()
    {
        var p = Current();
        if (p == null || p.IsStored) return;
        held = null;
        if (p.IsSelected) ExitSelect(p);      // 退出选择后由 PaintingItem 自己走归位
        else p.ReturnHomeNow();
    }

    void ToggleBag()
    {
        var bp = Backpack.Instance;
        if (bp != null) bp.TogglePanel();
    }

    void ToggleInspect()
    {
        if (held != null)
        {
            held.ReturnHomeNow();
            held = null;
            return;
        }
        var p = Current();
        if (p == null || p.IsStored || p.IsSelected) return;   // 抓着的时候不端详，避免两套逻辑打架
        held = p;
        p.PickUpForKeyboard();
    }

    static void ExitSelect(PaintingItem p)
    {
        var grab = p.GetComponent<XRGrabInteractable>();
        if (grab == null || !grab.isSelected) return;
        var mgr = grab.interactionManager;
        if (mgr == null || grab.interactorsSelecting.Count == 0) return;
        mgr.SelectExit(grab.interactorsSelecting[0], grab);
    }
}
