using UnityEngine;

public class PaintingHover : MonoBehaviour
{
    public float maxDistance = 8f;
    public LayerMask mask = ~0;
    Camera cam;
    PaintingItem current;

    public PaintingItem Current { get { return current; } }

    void Awake() { cam = Camera.main; }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        PaintingItem hit = null;
        RaycastHit info;
        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out info, maxDistance, mask))
            hit = info.collider.GetComponentInParent<PaintingItem>();
        if (hit != null && !hit.gameObject.activeInHierarchy) hit = null;
        if (hit != current)
        {
            if (current != null && !current.IsSelected) current.ShowLabel(false);
            current = hit;
            if (current != null) current.ShowLabel(true);
        }
    }
}
