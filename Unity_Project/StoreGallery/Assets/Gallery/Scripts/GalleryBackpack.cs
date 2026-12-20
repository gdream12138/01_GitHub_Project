using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// CS423 融合工程 —— 画廊背包（缩略图墙版）
//   F     ：把手上拿着的画收进背包；手上没有时，把射线指着的那幅收进背包
//   I     ：开关背包面板
//   1–9/0 ：选中当前页第 1–10 幅
//   ← / → ：上一幅 / 下一幅
//   Q / E ：上一页 / 下一页
//   Enter ：把选中的画放回它原来挂的那面墙
//   Esc   ：关闭面板
// 面板是相机下的世界空间画布，模拟器和真机 HMD 里都能看到。
public class GalleryBackpack : MonoBehaviour
{
    public static GalleryBackpack Instance;

    const int Cols = 5;
    const int Rows = 2;
    const int PerPage = Cols * Rows;

    class Slot
    {
        public GameObject root;
        public Image frame;
        public RawImage thumb;
        public Text index;
    }

    public float panelDistance = 0.75f;
    public float minDistance = 0.26f;
    Vector3 baseScale;

    readonly List<PaintingItem> stored = new List<PaintingItem>();
    readonly List<Slot> slots = new List<Slot>();

    GameObject panelRoot;
    GameObject badgeRoot;
    Text badgeText;
    Text header;
    Text hint;
    Text toastText;
    GameObject toastRoot;
    Font font;

    bool open;
    int page;
    int selectedOnPage = -1;
    float toastUntil;

    int PageCount { get { return Mathf.Max(1, Mathf.CeilToInt(stored.Count / (float)PerPage)); } }
    public int Count { get { return stored.Count; } }
    public bool IsOpen { get { return open; } }
    public IReadOnlyList<PaintingItem> Stored { get { return stored; } }

    void Awake() { Instance = this; }

    void Start()
    {
        Build();
        Refresh();
    }

    // ---------------- 对外接口 ----------------

    public bool Add(PaintingItem p)
    {
        if (p == null) return false;
        if (stored.Contains(p)) return false;   // 已在背包里（注意不能用 IsStored 判断：F 收画前会先标记）
        stored.Add(p);
        p.Store();
        page = (stored.Count - 1) / PerPage;
        selectedOnPage = (stored.Count - 1) % PerPage;
        Refresh();
        Flash("已收入背包：《" + p.title + "》 共 " + stored.Count + " 幅");
        return true;
    }

    // 把背包里第 index 幅（全局序号）放回原位
    public bool ReturnStored(int index)
    {
        if (index < 0 || index >= stored.Count) return false;
        var p = stored[index];
        stored.RemoveAt(index);
        p.PutBackHome();
        if (stored.Count == 0) { page = 0; selectedOnPage = -1; }
        else
        {
            page = Mathf.Clamp(page, 0, PageCount - 1);
            selectedOnPage = Mathf.Clamp(selectedOnPage, 0, Mathf.Min(PerPage, stored.Count - page * PerPage) - 1);
        }
        Refresh();
        Flash("《" + p.title + "》已放回原位");
        return true;
    }

    public void TogglePanel() { if (open) Close(); else Open(); }

    // 自检用：当前页实际画出缩略图的格数
    public int VisibleThumbCount()
    {
        int n = 0;
        foreach (var s in slots) if (s.thumb != null && s.thumb.enabled && s.thumb.texture != null) n++;
        return n;
    }

    public bool PanelActive { get { return panelRoot != null && panelRoot.activeSelf; } }

    public void Open()
    {
        open = true;
        page = Mathf.Clamp(page, 0, PageCount - 1);
        if (selectedOnPage < 0 && stored.Count > 0) selectedOnPage = 0;
        if (panelRoot != null) panelRoot.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        open = false;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    public void Flash(string msg)
    {
        if (toastText == null) return;
        toastText.text = msg;
        if (toastRoot != null) toastRoot.SetActive(true);
        toastUntil = Time.time + 2.4f;
    }

    // ---------------- 输入 ----------------

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (toastRoot != null && toastRoot.activeSelf && Time.time > toastUntil)
            toastRoot.SetActive(false);

        if (kb.iKey.wasPressedThisFrame) { TogglePanel(); return; }

        if (kb.fKey.wasPressedThisFrame) { StoreCurrent(); return; }

        if (!open) return;

        if (kb.escapeKey.wasPressedThisFrame) { Close(); return; }
        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { ReturnSelected(); return; }

        if (kb.qKey.wasPressedThisFrame && page > 0) { page--; selectedOnPage = 0; Refresh(); }
        if (kb.eKey.wasPressedThisFrame && page < PageCount - 1) { page++; selectedOnPage = 0; Refresh(); }

        if (kb.leftArrowKey.wasPressedThisFrame) Step(-1);
        if (kb.rightArrowKey.wasPressedThisFrame) Step(1);

        int digit = -1;
        if (kb.digit1Key.wasPressedThisFrame) digit = 0;
        else if (kb.digit2Key.wasPressedThisFrame) digit = 1;
        else if (kb.digit3Key.wasPressedThisFrame) digit = 2;
        else if (kb.digit4Key.wasPressedThisFrame) digit = 3;
        else if (kb.digit5Key.wasPressedThisFrame) digit = 4;
        else if (kb.digit6Key.wasPressedThisFrame) digit = 5;
        else if (kb.digit7Key.wasPressedThisFrame) digit = 6;
        else if (kb.digit8Key.wasPressedThisFrame) digit = 7;
        else if (kb.digit9Key.wasPressedThisFrame) digit = 8;
        else if (kb.digit0Key.wasPressedThisFrame) digit = 9;
        if (digit >= 0)
        {
            selectedOnPage = digit;
            Refresh();
        }
    }

    // 面板挂在视线前方；若前方有比面板更近的物体，就缩到它前面，
    // 并按距离等比缩放，保证视觉大小不变（避免被墙面、桌子、手持物挡住）。
    void LateUpdate()
    {
        if (baseScale == Vector3.zero) return;
        var cam = Camera.main;
        if (cam == null) return;

        float d = panelDistance;
        RaycastHit hit;
        var origin = cam.transform.position + cam.transform.forward * 0.06f;
        if (Physics.Raycast(origin, cam.transform.forward, out hit, panelDistance + 0.25f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance > 0.05f && hit.distance < panelDistance)
                d = Mathf.Clamp(hit.distance + 0.06f, minDistance, panelDistance);
        }
        transform.localPosition = new Vector3(0f, -0.02f, d);
        transform.localRotation = Quaternion.identity;
        transform.localScale = baseScale * (d / panelDistance);
    }

    void Step(int dir)
    {
        if (stored.Count == 0) return;
        int total = stored.Count - page * PerPage;
        total = Mathf.Min(PerPage, total);
        selectedOnPage = (selectedOnPage + dir + total) % total;
        Refresh();
    }

    // F 键走这里：抓起中的画 > 射线正悬停的画 > 视线正对着的画
    public bool StoreCurrent()
    {
        PaintingItem p = CurrentTarget();
        if (p == null)
        {
            Flash("没对准画：把射线指向画，或先按住 G 拿起再按 F");
            return false;
        }
        p.MarkStored();          // 先标记，避免退出选择时触发归位
        ExitSelect(p);
        return Add(p);
    }

    void ReturnSelected()
    {
        if (selectedOnPage < 0) { Flash("先用 1–9 选一幅"); return; }
        int index = page * PerPage + selectedOnPage;
        if (index >= stored.Count) { Flash("这一格是空的"); return; }
        ReturnStored(index);
    }

    // 手上正抓着的优先，其次是射线正悬停的，最后退一步用视线射线兜底
    static PaintingItem CurrentTarget()
    {
        var all = Object.FindObjectsByType<PaintingItem>(FindObjectsSortMode.None);
        foreach (var p in all) if (p != null && p.IsSelected) return p;
        foreach (var p in all) if (p != null && p.IsHovered) return p;

        var cam = Camera.main;
        if (cam != null)
        {
            var hits = Physics.RaycastAll(cam.transform.position, cam.transform.forward, 15f, ~0, QueryTriggerInteraction.Ignore);
            if (hits != null && hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var h in hits)
                {
                    if (h.collider == null) continue;
                    var p = h.collider.GetComponentInParent<PaintingItem>();
                    if (p != null) return p;
                    break;   // 第一层挡住的东西不是画，就认为没对准
                }
            }
        }
        return null;
    }

    static void ExitSelect(PaintingItem p)
    {
        var grab = p.GetComponent<XRGrabInteractable>();
        if (grab == null || !grab.isSelected) return;
        var mgr = grab.interactionManager;
        if (mgr == null || grab.interactorsSelecting.Count == 0) return;
        mgr.SelectExit(grab.interactorsSelecting[0], grab);
    }

    // ---------------- 界面 ----------------

    void Build()
    {
        font = MakeFont(28);

        var canvas = gameObject.GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 40;

        var rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(1000f, 640f);
        baseScale = Vector3.one * 0.0007f;              // 约 70 x 45 cm
        transform.localScale = baseScale;

        var cam = Camera.main;
        if (cam != null)
        {
            transform.SetParent(cam.transform, false);
            transform.localPosition = new Vector3(0f, -0.02f, panelDistance);
            transform.localRotation = Quaternion.identity;
        }

        // ---- 常驻角标 ----
        badgeRoot = MakeBox(transform, "Badge", new Vector2(0.02f, 1.02f), new Vector2(0.46f, 1.11f),
            new Color(0.05f, 0.07f, 0.10f, 0.88f));
        badgeText = MakeText(badgeRoot.transform, font, 22, TextAnchor.MiddleLeft,
            new Vector2(0.04f, 0f), new Vector2(1f, 1f), "");
        badgeText.color = new Color(1f, 0.87f, 0.55f);

        // ---- 主面板 ----
        panelRoot = MakeBox(transform, "Panel", Vector2.zero, Vector2.one,
            new Color(0.045f, 0.06f, 0.085f, 0.975f));

        header = MakeText(panelRoot.transform, font, 32, TextAnchor.MiddleLeft,
            new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.98f), "");
        header.color = new Color(1f, 0.86f, 0.45f);

        // 缩略图网格
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                int i = r * Cols + c;
                float cw = 0.94f / Cols;
                float ch = 0.62f / Rows;
                float x0 = 0.03f + c * cw;
                float y1 = 0.88f - r * ch;
                var cell = MakeBox(panelRoot.transform, "Slot" + i,
                    new Vector2(x0 + 0.004f, y1 - ch + 0.008f),
                    new Vector2(x0 + cw - 0.004f, y1 - 0.008f),
                    new Color(0.10f, 0.12f, 0.15f, 0.9f));

                var s = new Slot();
                s.root = cell;
                s.frame = cell.GetComponent<Image>();

                var thumbGo = new GameObject("Thumb", typeof(RectTransform), typeof(RawImage));
                thumbGo.transform.SetParent(cell.transform, false);
                var trt = (RectTransform)thumbGo.transform;
                trt.anchorMin = new Vector2(0.03f, 0.06f);
                trt.anchorMax = new Vector2(0.97f, 0.94f);
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                s.thumb = thumbGo.GetComponent<RawImage>();
                s.thumb.raycastTarget = false;
                s.thumb.enabled = false;

                var idxGo = new GameObject("No", typeof(RectTransform), typeof(Text));
                idxGo.transform.SetParent(cell.transform, false);
                var irt = (RectTransform)idxGo.transform;
                irt.anchorMin = new Vector2(0f, 0.80f);
                irt.anchorMax = new Vector2(0.22f, 1f);
                irt.offsetMin = Vector2.zero;
                irt.offsetMax = Vector2.zero;
                s.index = idxGo.GetComponent<Text>();
                s.index.font = font;
                s.index.fontSize = 20;
                s.index.alignment = TextAnchor.MiddleCenter;
                s.index.color = new Color(1f, 0.95f, 0.75f);
                s.index.raycastTarget = false;

                slots.Add(s);
            }
        }

        hint = MakeText(panelRoot.transform, font, 23, TextAnchor.MiddleCenter,
            new Vector2(0.03f, 0.135f), new Vector2(0.97f, 0.215f), "");
        hint.color = new Color(0.82f, 0.88f, 0.95f);

        // ---- 提示条（挂在画布根上，面板关着也能看到） ----
        toastRoot = MakeBox(transform, "Toast", new Vector2(0.03f, -0.13f), new Vector2(0.97f, -0.04f),
            new Color(0.08f, 0.32f, 0.20f, 0.95f));
        toastText = MakeText(toastRoot.transform, font, 24, TextAnchor.MiddleCenter,
            new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f), "");
        toastText.color = Color.white;
        toastRoot.SetActive(false);

        panelRoot.SetActive(false);
        open = false;
    }

    void Refresh()
    {
        if (badgeText != null) badgeText.text = "背包 " + stored.Count + " 幅　F 收入 / I 打开";
        if (panelRoot == null) return;

        page = Mathf.Clamp(page, 0, PageCount - 1);
        if (header != null)
        {
            string s = "背包 · 已收 " + stored.Count + " 幅";
            if (PageCount > 1) s += "（第 " + (page + 1) + "/" + PageCount + " 页）";
            header.text = s;
        }

        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            int index = page * PerPage + i;
            bool has = index < stored.Count;
            s.root.SetActive(true);
            s.index.text = has ? (index + 1).ToString() : "";
            s.thumb.texture = null;
            s.thumb.enabled = false;

            bool sel = has && i == selectedOnPage;
            if (has)
            {
                var p = stored[index];
                var tex = p.ThumbnailTexture;
                if (tex != null)
                {
                    s.thumb.texture = tex;
                    s.thumb.enabled = true;
                    float texA = tex.width / (float)tex.height;
                    float boxA = 0.94f;
                    if (texA > boxA) { float h = boxA / texA; s.thumb.uvRect = new Rect(0f, (1f - h) * 0.5f, 1f, h); }
                    else { float w = texA / boxA; s.thumb.uvRect = new Rect((1f - w) * 0.5f, 0f, w, 1f); }
                }
                s.frame.color = sel ? new Color(0.95f, 0.68f, 0.20f, 0.96f) : new Color(0.16f, 0.19f, 0.23f, 0.92f);
            }
            else
            {
                s.frame.color = new Color(0.08f, 0.09f, 0.11f, 0.55f);
            }
        }

        if (hint != null)
        {
            if (stored.Count == 0)
                hint.text = "背包是空的 —— 对着画按 F 收入";
            else if (selectedOnPage >= 0 && page * PerPage + selectedOnPage < stored.Count)
            {
                var p = stored[page * PerPage + selectedOnPage];
                hint.text = "已选 №" + (page * PerPage + selectedOnPage + 1) + "《" + p.title + "》　Enter 放回原位　←/→ 切换";
            }
            else
                hint.text = "1–9/0 或 ←/→ 选一幅，Enter 放回原位，Esc 关闭";
        }
    }

    // ---------------- 小工具 ----------------

    static Font MakeFont(int size)
    {
        try
        {
            var f = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "Noto Sans CJK SC", "Arial" }, size);
            if (f != null) return f;
        }
        catch { }
        try { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch { }
        return null;
    }

    static GameObject MakeBox(Transform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    static Text MakeText(Transform parent, Font font, int size, TextAnchor anchor,
        Vector2 min, Vector2 max, string initial)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.text = initial;
        return t;
    }
}
