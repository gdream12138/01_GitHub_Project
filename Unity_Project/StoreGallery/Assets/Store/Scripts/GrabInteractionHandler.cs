// CS423 便利店 —— 抓取 / 检视 / 收纳总控
// 抓起来：浮出信息卡；按 G 松手回到货架原位
// 按扳机（或 F）：直接收进背包，商品从场景中消失并计入清单
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class GrabInteractionHandler : MonoBehaviour
{
    class ItemRecord
    {
        public XRGrabInteractable grab;
        public Vector3 homePos;
        public Quaternion homeRot;
        public bool returning;
    }

    readonly List<ItemRecord> records = new List<ItemRecord>();
    readonly Dictionary<XRGrabInteractable, ItemRecord> byGrab = new Dictionary<XRGrabInteractable, ItemRecord>();
    readonly HashSet<GameObject> bagging = new HashSet<GameObject>();

    InspectCard card;
    XRGrabInteractable held;

    public bool IsHolding => held != null;

    void Start()
    {
        card = InspectCard.Create();

        var grabs = FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None);
        foreach (var g in grabs)
        {
            var rec = new ItemRecord
            {
                grab = g,
                homePos = g.transform.position,
                homeRot = g.transform.rotation
            };
            records.Add(rec);
            byGrab[g] = rec;

            var captured = rec;
            g.selectEntered.AddListener(_ => OnGrabbed(captured));
            g.selectExited.AddListener(_ => OnReleased(captured));
        }

        Debug.Log("[CS423] 交互系统就绪：监听商品 " + records.Count + " 件");
    }

    void OnGrabbed(ItemRecord rec)
    {
        rec.returning = false;
        held = rec.grab;

        if (card != null)
        {
            // 展示件（机甲）走单独的文案，且提示不能入包
            var exhibit = rec.grab.GetComponent<MechInspectOnly>();
            card.Show(rec.grab.transform, exhibit != null
                ? exhibit.CardText
                : StoreItemInfo.Describe(rec.grab.gameObject) + "\nG 拿起/放下   F 放入背包");
        }
    }

    void OnReleased(ItemRecord rec)
    {
        if (held == rec.grab) held = null;
        if (card != null) card.Hide();

        var go = rec.grab.gameObject;
        if (bagging.Remove(go))
        {
            rec.returning = false;
            if (InventorySystem.Instance != null) InventorySystem.Instance.Add(go);
            go.SetActive(false);                 // 已收进背包，从场景移除
            return;
        }

        if (rec.returning) return;
        StartCoroutine(ReturnHome(rec));
    }

    // 由 PlayerInputRouter 调用：把当前手里的商品收进背包
    public bool PutHeldIntoBag()
    {
        if (held == null) return false;

        var go = held.gameObject;
        if (bagging.Contains(go)) return false;

        // 展示件只允许拿起查看，拒绝入包
        var exhibit = held.GetComponent<MechInspectOnly>();
        if (exhibit != null)
        {
            if (card != null)
                card.Show(held.transform, exhibit.CardText + "\n<不能放入背包>");
            if (InventorySystem.Instance != null)
                InventorySystem.Instance.Toast(exhibit.RejectHint);
            Debug.Log("[CS423] 展示件拒绝入包：" + go.name);
            return false;
        }

        var mgr = held.interactionManager;
        if (mgr == null || held.interactorsSelecting.Count == 0) return false;

        bagging.Add(go);
        mgr.SelectExit(held.interactorsSelecting[0], held);   // 触发 OnReleased，在那里入包
        return true;
    }

    // 由 PlayerInputRouter 调用：立即放回货架（不再等待松手）
    public bool ReturnHeld()
    {
        if (held == null) return false;

        var mgr = held.interactionManager;
        if (mgr == null || held.interactorsSelecting.Count == 0) return false;

        mgr.SelectExit(held.interactorsSelecting[0], held);   // 触发 OnReleased，在那里归位
        return true;
    }

    IEnumerator ReturnHome(ItemRecord rec)
    {
        rec.returning = true;
        yield return new WaitForSeconds(0.5f);
        if (!rec.returning) yield break;                 // 这期间又被拿起来了

        var t = rec.grab.transform;
        Vector3 fromPos = t.position;
        Quaternion fromRot = t.rotation;
        const float dur = 0.35f;
        float el = 0f;

        while (el < dur)
        {
            if (!rec.returning) yield break;
            el += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, el / dur);
            t.position = Vector3.Lerp(fromPos, rec.homePos, k);
            t.rotation = Quaternion.Slerp(fromRot, rec.homeRot, k);
            yield return null;
        }

        t.position = rec.homePos;
        t.rotation = rec.homeRot;
        rec.returning = false;
    }
}
