using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class Backpack : MonoBehaviour
{
    public static Backpack Instance;

    public Transform anchor;
    public WorldLabel hud;
    public WorldLabel panel;
    public float storeRadius = 0.85f;
    public readonly List<string> items = new List<string>();

    void Awake()
    {
        Instance = this;
        if (anchor == null) anchor = transform;
        UpdateHud();
    }

    public bool TryStore(PaintingItem p)
    {
        if (p == null) return false;
        float d = Vector3.Distance(p.transform.position, anchor.position);
        if (d > storeRadius) return false;
        items.Add(p.title);
        p.Store();
        UpdateHud();
        return true;
    }

    public bool ForceStore(PaintingItem p)
    {
        if (p == null) return false;
        items.Add(p.title);
        p.Store();
        UpdateHud();
        return true;
    }

    public void TogglePanel()
    {
        if (panel == null) return;
        bool show = !panel.gameObject.activeSelf;
        panel.gameObject.SetActive(show);
        if (show) RefreshPanel();
    }

    public void RefreshPanel()
    {
        if (panel == null) return;
        var sb = new StringBuilder();
        sb.Append("背包 (").Append(items.Count).Append(" 幅)\n");
        if (items.Count == 0)
        {
            sb.Append("—— 空空如也 ——");
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (i >= 8) { sb.Append("…… 还有 ").Append(items.Count - 8).Append(" 幅"); break; }
                sb.Append(i + 1).Append(". ").Append(items[i]).Append('\n');
            }
        }
        panel.SetText(sb.ToString());
    }

    void UpdateHud()
    {
        if (hud != null) hud.SetText("背包: " + items.Count + " 件");
        if (panel != null && panel.gameObject.activeSelf) RefreshPanel();
    }
}
