using UnityEngine;
using UnityEngine.UI;

public class WorldLabel : MonoBehaviour
{
    public Text text;
    public Image panel;
    public bool billboard = true;

    public void SetText(string s)
    {
        if (text != null) text.text = s;
    }

    void LateUpdate()
    {
        if (!billboard) return;
        var cam = Camera.main;
        if (cam == null) return;
        transform.rotation = Quaternion.LookRotation(cam.transform.position - transform.position, Vector3.up);
    }

    public static WorldLabel Create(Transform parent, Vector3 localPos, float width, float height, int fontSize, Font font, string initial)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = new Vector3(-0.001f, 0.001f, 0.001f);

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width / 0.001f, height / 0.001f);

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panelGo.transform.SetParent(go.transform, false);
        var prt = panelGo.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;
        var img = panelGo.GetComponent<Image>();
        img.color = new Color(0.04f, 0.05f, 0.07f, 0.72f);

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(go.transform, false);
        var trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(12f, 6f);
        trt.offsetMax = new Vector2(-12f, -6f);
        var t = textGo.GetComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(1f, 0.97f, 0.9f);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.text = initial;

        var ol = textGo.AddComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.85f);
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        var wl = go.AddComponent<WorldLabel>();
        wl.text = t;
        wl.panel = img;
        return wl;
    }
}
