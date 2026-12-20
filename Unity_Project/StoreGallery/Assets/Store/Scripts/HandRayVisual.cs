// CS423 便利店 —— 手部瞄准提示
// 每条手柄上挂一条细射线 + 命中点圆点：指向可抓取商品时变绿，其余情况淡蓝
// 不参与抓取逻辑，只做可视化，避免和 XR Interaction Toolkit 射线的显示冲突
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class HandRayVisual : MonoBehaviour
{
    public float maxDistance = 6f;
    public float lineWidth = 0.006f;
    public float dotSize = 0.022f;
    public Color idleColor = new Color(0.55f, 0.80f, 1f);
    public Color hoverColor = new Color(0.35f, 1f, 0.55f);

    LineRenderer line;
    Transform dot;
    Material lineMat;
    Material dotMat;

    void Awake()
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        lineMat = new Material(shader) { name = "M_HandRay" };
        dotMat = new Material(shader) { name = "M_AimDot" };

        // 射线单独一个子物体，避免覆盖手柄上已有的传送射线
        var lineGo = new GameObject("AimLine");
        lineGo.transform.SetParent(transform, false);
        line = lineGo.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.numCapVertices = 4;
        line.textureMode = LineTextureMode.Stretch;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        var dotGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dotGo.name = "AimDot";
        Destroy(dotGo.GetComponent<Collider>());          // 别挡住自己的射线
        dotGo.transform.localScale = Vector3.one * dotSize;
        var dr = dotGo.GetComponent<MeshRenderer>();
        dr.material = dotMat;
        dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        dot = dotGo.transform;
    }

    void LateUpdate()
    {
        Vector3 origin = transform.position + transform.forward * 0.04f;
        Vector3 dir = transform.forward;
        Vector3 end = origin + dir * maxDistance;
        bool hovering = false;

        // 跳过结构碰撞层(11)：货架/冷柜/促销台的碰撞体只挡人，不该挡住瞄准射线
        int aimMask = ~(1 << 11);
        if (Physics.Raycast(origin, dir, out RaycastHit hit, maxDistance, aimMask, QueryTriggerInteraction.Ignore))
        {
            end = hit.point;
            hovering = hit.collider.GetComponentInParent<XRGrabInteractable>() != null;
        }

        line.startWidth = lineWidth;
        line.endWidth = lineWidth * 0.45f;
        line.SetPosition(0, origin);
        line.SetPosition(1, end);

        dot.position = end;
        dot.localScale = Vector3.one * (hovering ? dotSize * 1.9f : dotSize);

        Color c = hovering ? hoverColor : idleColor;
        ApplyColor(lineMat, c);
        ApplyColor(dotMat, c);
    }

    static void ApplyColor(Material m, Color c)
    {
        if (m == null) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
    }

    void OnDestroy()
    {
        if (dot != null) Destroy(dot.gameObject);
        if (lineMat != null) Destroy(lineMat);
        if (dotMat != null) Destroy(dotMat);
    }
}
