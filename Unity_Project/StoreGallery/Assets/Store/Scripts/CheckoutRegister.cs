// CS423 便利店 —— 收银台
// 用射线对准收银机按 G：背包里的东西一次性结账，返回合计金额
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class CheckoutRegister : MonoBehaviour
{
    XRSimpleInteractable simple;

    void Start()
    {
        simple = GetComponent<XRSimpleInteractable>();
        if (simple == null)
        {
            Debug.LogWarning("[CS423] 收银机上没有 XRSimpleInteractable，结账不可用");
            return;
        }
        simple.selectEntered.AddListener(_ => OnSelected());
    }

    void OnSelected()
    {
        if (InventorySystem.Instance == null) return;
        InventorySystem.Instance.Toast(InventorySystem.Instance.Checkout());
    }
}
