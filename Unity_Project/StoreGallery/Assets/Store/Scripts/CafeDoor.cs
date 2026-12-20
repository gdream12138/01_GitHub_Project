// CS423 咖啡店 —— 感应玻璃门
// 两扇外开门各自绕自己的铰链转：玩家走近自动推开，走远自动合上
// 不改层级、不挂碰撞，只按"关/开"两套姿态插值，避免把玩家卡在门框里
using UnityEngine;

public class CafeDoor : MonoBehaviour
{
    public Transform leafL;
    public Transform leafR;

    public Vector3 posLClosed = Vector3.zero;
    public Vector3 posLOpen = Vector3.zero;
    public Quaternion closedL = Quaternion.identity;
    public Quaternion openL = Quaternion.identity;

    public Vector3 posRClosed = Vector3.zero;
    public Vector3 posROpen = Vector3.zero;
    public Quaternion closedR = Quaternion.identity;
    public Quaternion openR = Quaternion.identity;

    public Vector3 doorCenter;
    public float near = 2.2f;
    public float speed = 6f;

    Camera cam;
    bool open;

    void Awake()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var cams = Camera.allCameras;
            if (cams.Length > 0) cam = cams[0];
        }
        Apply(0f);
    }

    void Update()
    {
        if (cam != null)
        {
            Vector3 p = cam.transform.position;
            float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(doorCenter.x, doorCenter.z));
            open = d < near;
        }
        Apply(Time.deltaTime * speed);
    }

    void Apply(float t)
    {
        if (leafL != null)
        {
            leafL.position = Vector3.Lerp(leafL.position, open ? posLOpen : posLClosed, t);
            leafL.rotation = Quaternion.Slerp(leafL.rotation, open ? openL : closedL, t);
        }
        if (leafR != null)
        {
            leafR.position = Vector3.Lerp(leafR.position, open ? posROpen : posRClosed, t);
            leafR.rotation = Quaternion.Slerp(leafR.rotation, open ? openR : closedR, t);
        }
    }
}
