// CS423 便利店 —— 背包面板
// 跟随视角的世界空间面板：按 I 开关，显示已选商品清单与合计；另有一条短暂提示条
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BackpackPanel : MonoBehaviour
{
    public static BackpackPanel Instance;

    GameObject panelRoot;
    Text header;
    Text body;
    GameObject toastRoot;
    Text toastText;
    float toastUntil;
    bool open;

    public static BackpackPanel Create(Camera cam)
    {
        var go = new GameObject("BackpackPanel");
        var p = go.AddComponent<BackpackPanel>();
        p.Build(cam);
        return p;
    }

    void Awake()
    {
        Instance = this;
    }

    void Build(Camera cam)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(600f, 460f);
        transform.localScale = Vector3.one * 0.00055f;   // 约 33 x 25 cm

        if (cam != null)
        {
            transform.SetParent(cam.transform, false);
            transform.localPosition = new Vector3(0f, 0.01f, 0.62f);
            transform.localRotation = Quaternion.identity;
        }

        var font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "Arial" }, 34);

        // ---- 主面板 ----
        panelRoot = new GameObject("Panel", typeof(RectTransform));
        panelRoot.transform.SetParent(transform, false);
        var prt = (RectTransform)panelRoot.transform;
        prt.anchorMin = new Vector2(0f, 0.17f);
        prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;

        AddBg(panelRoot.transform, new Color(0.05f, 0.07f, 0.10f, 0.93f));

        header = AddText(panelRoot.transform, font, 34, TextAnchor.MiddleLeft,
            new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.96f));
        header.color = new Color(1f, 0.86f, 0.45f);

        body = AddText(panelRoot.transform, font, 26, TextAnchor.UpperLeft,
            new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.82f));
        body.color = Color.white;

        // ---- 提示条 ----
        toastRoot = new GameObject("Toast", typeof(RectTransform));
        toastRoot.transform.SetParent(transform, false);
        var trt = (RectTransform)toastRoot.transform;
        trt.anchorMin = new Vector2(0.04f, 0.02f);
        trt.anchorMax = new Vector2(0.96f, 0.15f);
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        AddBg(toastRoot.transform, new Color(0.08f, 0.32f, 0.20f, 0.95f));
        toastText = AddText(toastRoot.transform, font, 26, TextAnchor.MiddleCenter,
            new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
        toastRoot.SetActive(false);

        panelRoot.SetActive(false);
        open = false;
    }

    void AddBg(Transform parent, Color color)
    {
        var go = new GameObject("BG", typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    Text AddText(Transform parent, Font font, int size, TextAnchor anchor, Vector2 min, Vector2 max)
    {
        var go = new GameObject("Text", typeof(Text));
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
        t.text = "";
        return t;
    }

    public void SetContent(string headerText, string bodyText)
    {
        if (header != null) header.text = headerText;
        if (body != null) body.text = bodyText;
    }

    public void Toggle()
    {
        open = !open;
        if (panelRoot != null) panelRoot.SetActive(open);
    }

    public void Flash(string msg)
    {
        if (toastText == null) return;
        toastText.text = msg;
        toastRoot.SetActive(true);
        toastUntil = Time.time + 2.2f;
    }

    void Update()
    {
        if (toastRoot != null && toastRoot.activeSelf && Time.time > toastUntil)
            toastRoot.SetActive(false);
    }
}
