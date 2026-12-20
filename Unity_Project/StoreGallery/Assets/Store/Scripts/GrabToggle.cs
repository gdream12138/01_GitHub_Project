using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// CS423 融合工程 —— 点按抓取（toggle），两个场景共用同一份
//   按一下 G：把准星指着的物体抓在手上，之后不用一直按着
//   再按一下 G：放下，走各场景自己的归位逻辑
//
// 为什么用 StartManualInteraction 而不是 interactionManager.SelectEnter：
//   XRI 的选中状态默认跟「手柄按键」绑定（isSelectActive 会读 selectInteractionState）。
//   用 SelectEnter 强行选中后，一旦按键状态变化（比如 G 在模拟器里正好被绑成 Grip），
//   选中就会被自动取消 —— 表现就是「必须一直按着 G，松开就归位」。
//   而 StartManualInteraction 会让 isPerformingManualInteraction 为 true，
//   isSelectActive 直接返回 true，彻底脱离按键状态，直到手动 EndManualInteraction。
//
// 另外 rig 下有多条 XRRayInteractor（左右手各一条），不能写死第一条，
// 否则会出现「另一只手瞄准时按 G 没反应」。
public class GrabToggle : MonoBehaviour
{
    public Transform rig;
    public Key toggleKey = Key.G;

    XRRayInteractor[] rays;

    void Start()
    {
        if (rig == null) rig = transform;
        rays = rig.GetComponentsInChildren<XRRayInteractor>(true);
        if (rays == null || rays.Length == 0)
        {
            var one = FindFirstObjectByType<XRRayInteractor>();
            rays = one != null ? new[] { one } : new XRRayInteractor[0];
        }
        if (rays.Length == 0) Debug.LogWarning("[CS423] GrabToggle 未找到射线交互器，点按抓取不可用");
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || rays == null || rays.Length == 0) return;
        if (!kb[toggleKey].wasPressedThisFrame) return;

        // 1) 已经拿着 → 放下
        for (int i = 0; i < rays.Length; i++)
        {
            var r = rays[i];
            if (r == null) continue;

            if (r.isPerformingManualInteraction)
            {
                r.EndManualInteraction();
                Debug.Log("[CS423] 点按放下");
                return;
            }

            var held = r.firstInteractableSelected as XRGrabInteractable;
            if (held != null && held.isSelected)
            {
                var mgr = held.interactionManager;
                if (mgr != null) mgr.SelectExit((IXRSelectInteractor)r, (IXRSelectInteractable)held);
                Debug.Log("[CS423] 点按放下：" + held.name);
                return;
            }
        }

        // 2) 手上空着 → 拿起准星指着的
        for (int i = 0; i < rays.Length; i++)
        {
            var r = rays[i];
            if (r == null) continue;
            var hovered = r.interactablesHovered;
            for (int k = 0; k < hovered.Count; k++)
            {
                var grab = hovered[k] as XRGrabInteractable;
                if (grab == null || grab.isSelected) continue;
                r.StartManualInteraction((IXRSelectInteractable)grab);
                Debug.Log("[CS423] 点按拾取：" + grab.name);
                return;
            }
        }
    }
}
