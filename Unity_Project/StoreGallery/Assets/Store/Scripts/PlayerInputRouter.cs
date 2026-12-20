// CS423 便利店 —— 输入路由
// 用代码直接建 InputAction，避免再管一个 .inputactions 资源
//   放入背包：F（抓起物品后按 F，收进背包并计数）
//   开关背包：I
// 抓取/放下走 GrabToggle.cs（G 键，点按式：按一下抓起、再按一下放回），
// 归位由 GrabInteractionHandler 负责，与画廊共用同一套逻辑。
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputRouter : MonoBehaviour
{
    InputAction putInBag;
    InputAction toggleBag;
    GrabInteractionHandler handler;

    void Awake()
    {
        handler = GetComponent<GrabInteractionHandler>();

        putInBag = new InputAction("PutInBag", InputActionType.Button);
        putInBag.AddBinding("<Keyboard>/f");
        putInBag.AddBinding("<XRController>{RightHand}/primaryButton");
        putInBag.AddBinding("<XRController>{LeftHand}/primaryButton");

        toggleBag = new InputAction("ToggleBag", InputActionType.Button);
        toggleBag.AddBinding("<Keyboard>/i");
    }

    void OnEnable()
    {
        if (putInBag != null) putInBag.Enable();
        if (toggleBag != null) toggleBag.Enable();
    }

    void OnDisable()
    {
        if (putInBag != null) putInBag.Disable();
        if (toggleBag != null) toggleBag.Disable();
    }

    void OnDestroy()
    {
        if (putInBag != null) putInBag.Dispose();
        if (toggleBag != null) toggleBag.Dispose();
    }

    void Update()
    {
        if (putInBag != null && putInBag.WasPressedThisFrame() && handler != null)
            handler.PutHeldIntoBag();

        if (toggleBag != null && toggleBag.WasPressedThisFrame() && InventorySystem.Instance != null)
            InventorySystem.Instance.Toggle();
    }
}
