using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class PaintingItem : MonoBehaviour
{
    public string title = "Untitled";
    public string artist = "";
    public WorldLabel label;
    public Backpack backpack;
    // CS423 统一规则：松手一律归位，入包只能按 F。
    // 她原本是「松手时离背包锚点 0.85 m 内自动入包」，与便利店行为不一致，默认关闭。
    public bool autoStoreOnRelease = false;

    XRGrabInteractable grab;
    Vector3 homePos;
    Quaternion homeRot;
    Vector3 homeScale;
    bool stored;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        homePos = transform.position;
        homeRot = transform.rotation;
        homeScale = transform.localScale;
        if (label != null) label.gameObject.SetActive(false);
        if (grab != null)
        {
            EnsureAttachTransform();
            grab.hoverEntered.AddListener(OnHoverEnter);
            grab.hoverExited.AddListener(OnHoverExit);
            grab.selectEntered.AddListener(OnSelectEnter);
            grab.selectExited.AddListener(OnSelectExit);
        }
    }

    // 画的正面是本地 +Z（贴墙时朝向观众）。射线抓取时 XRI 会把 attachTransform 的 +Z
    // 对齐射线方向（朝远处），于是正面背对玩家，看到的是 2 cm 厚板的反面（图像上下颠倒）。
    // 这里补一个绕 Y 转 180° 的锚点，让被抓起来时正面回到人这一侧。
    void EnsureAttachTransform()
    {
        if (grab.attachTransform != null) return;
        var t = new GameObject("Attach_Flip180").transform;
        t.SetParent(transform, false);
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.Euler(0f, 180f, 0f);
        t.localScale = Vector3.one;
        grab.attachTransform = t;
    }

    void OnHoverEnter(HoverEnterEventArgs a) { ShowLabel(true); }
    void OnHoverExit(HoverExitEventArgs a) { if (grab == null || !grab.isSelected) ShowLabel(false); }
    void OnSelectEnter(SelectEnterEventArgs a) { ShowLabel(true); }

    void OnSelectExit(SelectExitEventArgs a)
    {
        ShowLabel(false);
        if (stored) return;
        if (autoStoreOnRelease && backpack != null && backpack.TryStore(this)) return;
        StartCoroutine(GoHome());
    }

    // 供统一输入层使用：先标记为已收，再退出选择，避免退出时触发归位
    public void MarkStored() { stored = true; }

    public void ShowLabel(bool on)
    {
        if (label == null) return;
        if (on) label.SetText(string.IsNullOrEmpty(artist) ? title : title + "\n" + artist);
        label.gameObject.SetActive(on);
    }

    public bool IsSelected { get { return grab != null && grab.isSelected; } }

    public bool IsHovered { get { return grab != null && grab.isHovered; } }

    public Vector3 HomePosition { get { return homePos; } }

    public Quaternion HomeRotation { get { return homeRot; } }

    // 背包缩略图：取画自身材质的贴图
    public Texture ThumbnailTexture
    {
        get
        {
            var r = GetComponentInChildren<Renderer>();
            if (r == null) return null;
            var m = r.sharedMaterial;
            if (m == null) return null;
            if (m.HasProperty("_BaseMap"))
            {
                var t = m.GetTexture("_BaseMap");
                if (t != null) return t;
            }
            return m.mainTexture;
        }
    }

    // 从背包里放回原位：复位（位置、朝向、原始缩放），重新可抓
    public void PutBackHome()
    {
        stored = false;
        transform.position = homePos;
        transform.rotation = homeRot;
        transform.localScale = homeScale;   // 画本身带整体缩放，绝不能设成 1
        gameObject.SetActive(true);
        if (grab != null) grab.enabled = true;
        ShowLabel(false);
    }

    public Vector3 HomeScale { get { return homeScale; } }

    public void Store()
    {
        stored = true;
        ShowLabel(false);
        gameObject.SetActive(false);
    }

    public bool IsStored { get { return stored; } }

    public void PickUpForKeyboard()
    {
        if (stored) return;
        if (grab != null) grab.enabled = false;
        ShowLabel(true);
    }

    public void ReturnHomeNow()
    {
        if (stored) return;
        transform.position = homePos;
        transform.rotation = homeRot;
        if (grab != null) grab.enabled = true;
        ShowLabel(false);
    }

    IEnumerator GoHome()
    {
        yield return new WaitForSeconds(0.8f);
        float t = 0f;
        Vector3 p0 = transform.position;
        Quaternion r0 = transform.rotation;
        while (t < 0.45f)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.45f);
            transform.position = Vector3.Lerp(p0, homePos, k);
            transform.rotation = Quaternion.Slerp(r0, homeRot, k);
            yield return null;
        }
        transform.position = homePos;
        transform.rotation = homeRot;
    }

}