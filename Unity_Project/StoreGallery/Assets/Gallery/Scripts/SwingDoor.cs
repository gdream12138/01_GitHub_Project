using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 可开关的门：键鼠看向门按 E 开关；VR 里用手/射线选中门板也能开关。
public class SwingDoor : MonoBehaviour
{
    public Transform pivot;
    public float openAngle = 96f;
    public float speedDeg = 260f;
    public bool open;

    float angle;

    void Awake()
    {
        if (pivot == null) pivot = transform;
        var si = GetComponentInChildren<XRSimpleInteractable>();
        if (si != null) si.selectEntered.AddListener(OnSelect);
    }

    void OnSelect(SelectEnterEventArgs args) { Toggle(); }

    public void Toggle() { open = !open; }

    void Update()
    {
        float target = open ? openAngle : 0f;
        if (Mathf.Abs(angle - target) > 0.05f)
        {
            angle = Mathf.MoveTowards(angle, target, speedDeg * Time.deltaTime);
            if (pivot != null) pivot.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        var kb = Keyboard.current;
        if (kb != null && kb[Key.E].wasPressedThisFrame && IsLookedAt()) Toggle();
    }

    bool IsLookedAt()
    {
        var cam = Camera.main;
        if (cam == null) return false;
        if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 4.5f)) return false;
        return hit.collider != null && hit.collider.transform.IsChildOf(transform);
    }
}
