// CS423 便利店 —— 悬浮商品信息卡
// 世界空间 Canvas，浮在被拿起的商品上方，始终朝向玩家，显示 SKU 名 / 品类 / 编号 / 价格
using UnityEngine;
using UnityEngine.UI;

public class InspectCard : MonoBehaviour
{
    Canvas canvas;
    Text label;
    Transform target;
    Camera cam;

    public static InspectCard Create()
    {
        var go = new GameObject("InspectCard");
        var card = go.AddComponent<InspectCard>();
        card.Build();
        go.SetActive(false);
        return card;
    }

    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(340f, 132f);
        transform.localScale = Vector3.one * 0.0011f;      // 卡片约 37 x 15 cm

        var bgGo = new GameObject("BG", typeof(Image));
        bgGo.transform.SetParent(transform, false);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        var img = bgGo.GetComponent<Image>();
        img.color = new Color(0.05f, 0.07f, 0.10f, 0.94f);
        img.raycastTarget = false;

        var txGo = new GameObject("Text", typeof(Text));
        txGo.transform.SetParent(transform, false);
        var txRt = txGo.GetComponent<RectTransform>();
        txRt.anchorMin = new Vector2(0.04f, 0.08f);
        txRt.anchorMax = new Vector2(0.96f, 0.92f);
        txRt.offsetMin = Vector2.zero;
        txRt.offsetMax = Vector2.zero;

        label = txGo.GetComponent<Text>();
        label.font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "Arial" }, 36);
        label.fontSize = 30;
        label.alignment = TextAnchor.MiddleLeft;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = "";
    }

    public void Show(Transform item, string text)
    {
        target = item;
        label.text = text;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        target = null;
        gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null)
        {
            var cams = Camera.allCameras;
            if (cams.Length > 0) cam = cams[0];
        }

        // 卡片浮在物件顶上：物件较高时（机甲 / 手办）抬到包围盒上方，避免卡片插进模型
        float up = 0.20f;
        var rs = target.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            up = Mathf.Max(0.20f, (b.max.y - target.position.y) + 0.10f);
        }
        transform.position = target.position + Vector3.up * up;

        if (cam != null)
        {
            // 正面朝向玩家（UI 从 -Z 侧看是正的）
            var dir = transform.position - cam.transform.position;
            if (dir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized);
        }
    }
}
