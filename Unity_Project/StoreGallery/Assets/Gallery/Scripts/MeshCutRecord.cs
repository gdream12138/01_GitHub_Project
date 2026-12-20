using UnityEngine;

// 记录原始网格，便于重建时从原始网格重新裁切门洞（场景里保存的是裁切后的网格资源）
public class MeshCutRecord : MonoBehaviour
{
    public Mesh original;
    public Mesh cut;
}
