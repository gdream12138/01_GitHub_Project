// CS423 便利店 —— 背包（购物车）数据层
// 收纳已选商品、累计金额、结账清空；界面由 BackpackPanel 负责
using System.Collections.Generic;
using UnityEngine;

public class InventorySystem : MonoBehaviour
{
    public static InventorySystem Instance;

    public class Entry
    {
        public string sku;
        public string form;
        public int serial;
        public float price;
    }

    readonly List<Entry> entries = new List<Entry>();
    BackpackPanel panel;

    public int Count => entries.Count;
    public IReadOnlyList<Entry> Entries => entries;

    public float Total
    {
        get
        {
            float t = 0f;
            foreach (var e in entries) t += e.price;
            return t;
        }
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var cams = Camera.allCameras;
            if (cams.Length > 0) cam = cams[0];
        }
        panel = BackpackPanel.Create(cam);
        Rebuild();
    }

    public void Add(GameObject item)
    {
        if (item == null) return;
        int sku = StoreItemInfo.SkuIndex(item);
        entries.Add(new Entry
        {
            sku = StoreItemInfo.DisplayName(item),
            form = StoreItemInfo.FormName(item.name),
            serial = StoreItemInfo.Serial(item.name),
            price = StoreItemInfo.Price(item.name, sku)
        });
        Rebuild();
        Toast("已放入背包：" + entries[entries.Count - 1].sku);
    }

    public void Toggle()
    {
        if (panel != null) panel.Toggle();
    }

    public string Checkout()
    {
        if (entries.Count == 0) return "背包还是空的，先去拿点东西";
        int n = entries.Count;
        float t = Total;
        entries.Clear();
        Rebuild();
        return "结账成功：共 " + n + " 件，¥ " + t.ToString("0.0") + "，欢迎下次光临";
    }

    public void Toast(string msg)
    {
        if (panel != null) panel.Flash(msg);
    }

    void Rebuild()
    {
        if (panel == null) return;
        panel.SetContent("背包  " + entries.Count + " 件    合计 ¥ " + Total.ToString("0.0"), BuildBody());
    }

    string BuildBody()
    {
        if (entries.Count == 0) return "（空）\n\n拿着商品按扳机 / F 键放入背包";

        var sb = new System.Text.StringBuilder();
        int shown = 0;
        foreach (var e in entries)
        {
            if (shown++ >= 10)
            {
                sb.Append("… 还有 ").Append(entries.Count - 10).Append(" 件\n");
                break;
            }
            sb.Append(e.sku).Append(" · ").Append(e.form)
              .Append("   ¥ ").Append(e.price.ToString("0.0")).Append('\n');
        }
        return sb.ToString();
    }
}
