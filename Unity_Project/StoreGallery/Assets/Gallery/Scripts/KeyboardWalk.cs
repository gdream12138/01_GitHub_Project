using UnityEngine;
using UnityEngine.InputSystem;

// 键鼠模拟 VR 的行走：直接驱动 XR Origin 的 CharacterController，
// 这样才能爬台阶、被墙体挡住、并且跟随地面高度。模拟器自带的 WASD 只平移头显姿态，无法上楼梯。
public class KeyboardWalk : MonoBehaviour
{
    public Transform rig;
    public Camera cam;
    public float speed = 2.4f;
    public float runSpeed = 4.2f;
    public float turnSpeed = 95f;

    CharacterController cc;
    float vy;
    Vector3 spawnPos;
    Quaternion spawnRot;

    void Start()
    {
        if (rig == null) rig = transform;
        if (cam == null) cam = Camera.main;
        cc = rig.GetComponent<CharacterController>();
        if (cc == null) cc = rig.GetComponentInChildren<CharacterController>();
        spawnPos = rig.position;
        spawnRot = rig.rotation;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || rig == null) return;

        float fwd = (kb[Key.W].isPressed ? 1f : 0f) - (kb[Key.S].isPressed ? 1f : 0f);
        float str = (kb[Key.D].isPressed ? 1f : 0f) - (kb[Key.A].isPressed ? 1f : 0f);
        // 方向键由模拟器负责转头（Look），这里不再重复旋转，避免转两倍

        Transform basis = cam != null ? cam.transform : rig;
        Vector3 f = Vector3.ProjectOnPlane(basis.forward, Vector3.up);
        Vector3 r = Vector3.ProjectOnPlane(basis.right, Vector3.up);
        if (f.sqrMagnitude < 0.0001f) f = Vector3.forward;
        f.Normalize();
        r.Normalize();
        Vector3 dir = f * fwd + r * str;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        float sp = speed;
        Vector3 delta = dir * sp * Time.deltaTime;

        if (cc != null && cc.enabled)
        {
            vy -= 9.81f * Time.deltaTime;
            if (cc.isGrounded && vy < 0f) vy = -1.5f;
            delta += Vector3.up * vy * Time.deltaTime;
            cc.Move(delta);
        }
        else
        {
            rig.position += delta;
        }

        if (rig.position.y < -30f)
        {
            if (cc != null) cc.enabled = false;
            rig.SetPositionAndRotation(spawnPos, spawnRot);
            if (cc != null) cc.enabled = true;
        }
    }
}
