// CS423 咖啡店 —— 咖啡杯
// 抓起/放下沿用便利店的 GrabToggle（首尾都在 Shift+C 与手柄扳机之间切换）
// 放下时往下找一个台面（桌面 / 柜台面 / 托盘）停住，找不到就回原位
// 喝一口：盖住咖啡液面，变成空杯
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class CafeCup : MonoBehaviour
{
    public Transform coffeeSurface;

    public bool IsEmpty { get; private set; }

    Vector3 homePos;
    Quaternion homeRot;
    bool haveHome;

    void Awake()
    {
        homePos = transform.position;
        homeRot = transform.rotation;
        haveHome = true;

        var grab = GetComponent<XRGrabInteractable>();
        if (grab != null)
        {
            grab.selectExited.AddListener(_ => SnapDown());
            grab.selectEntered.AddListener(_ =>
            {
                if (CafeOrderSystem.Instance != null) CafeOrderSystem.Instance.OnCupGrabbed();
            });
        }
    }

    public void Drink()
    {
        IsEmpty = true;
        if (coffeeSurface != null) coffeeSurface.gameObject.SetActive(false);
    }

    void SnapDown()
    {
        Vector3 from = transform.position + Vector3.up * 0.12f;
        if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
        {
            string n = hit.collider.name;
            bool isSurface = n.Contains("TableTop") || n.Contains("CounterTop") || n.Contains("CupTrayTop");
            if (isSurface)
            {
                transform.position = hit.point + Vector3.up * 0.004f;
                transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                return;
            }
        }
        if (haveHome)
        {
            transform.position = homePos;
            transform.rotation = homeRot;
        }
    }
}
