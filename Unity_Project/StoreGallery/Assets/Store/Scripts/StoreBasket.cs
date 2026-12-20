// CS423 便利店 —— 篮子道具
// 只负责生成篮子的可见几何（底板 + 四壁 + 提手），作为门口的自取篮摆件
// 实际的"装东西"由背包系统（InventorySystem）负责
using UnityEngine;

public class StoreBasket : MonoBehaviour
{
    public Vector3 innerSize = new Vector3(0.44f, 0.20f, 0.30f);

    // 由编辑器脚本调用，生成篮子的可见几何
    public void BuildVisual(Material mat)
    {
        if (transform.childCount > 0) return;

        float w = innerSize.x + 0.03f;
        float d = innerSize.z + 0.03f;
        float h = innerSize.y + 0.10f;
        const float t = 0.014f;

        MakePlate("Bottom", mat, new Vector3(w, t, d), new Vector3(0f, 0.01f, 0f));
        MakePlate("Wall_Front", mat, new Vector3(w, h, t), new Vector3(0f, h * 0.5f + 0.01f, d * 0.5f));
        MakePlate("Wall_Back", mat, new Vector3(w, h, t), new Vector3(0f, h * 0.5f + 0.01f, -d * 0.5f));
        MakePlate("Wall_Left", mat, new Vector3(t, h, d), new Vector3(-w * 0.5f, h * 0.5f + 0.01f, 0f));
        MakePlate("Wall_Right", mat, new Vector3(t, h, d), new Vector3(w * 0.5f, h * 0.5f + 0.01f, 0f));
        MakePlate("Handle_Front", mat, new Vector3(w * 0.6f, 0.035f, 0.035f), new Vector3(0f, h + 0.02f, d * 0.5f));
        MakePlate("Handle_Back", mat, new Vector3(w * 0.6f, 0.035f, 0.035f), new Vector3(0f, h + 0.02f, -d * 0.5f));
    }

    void MakePlate(string name, Material mat, Vector3 size, Vector3 localPos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;

        var col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);       // 只做视觉，不参与物理
        }

        var r = go.GetComponent<Renderer>();
        if (mat != null) r.sharedMaterial = mat;
    }
}
