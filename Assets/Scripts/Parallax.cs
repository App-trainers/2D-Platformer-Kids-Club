using UnityEngine;

// Moves a layer with the camera by `follow` (0 = fixed in the world, 1 = fixed on screen).
// Far layers use a high value so they seem to scroll slower than the ground: a sense of depth.
[DefaultExecutionOrder(10000)] // after the Cinemachine brain has moved the camera
public class Parallax : MonoBehaviour
{
    [Range(0f, 1f)] public float follow = 0.5f;
    public bool followY = false;

    Transform cam;
    Vector3 startPos, camStart;

    void Start()
    {
        cam = Camera.main != null ? Camera.main.transform : null;
        startPos = transform.position;
        if (cam != null) camStart = cam.position;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 d = cam.position - camStart;
        transform.position = new Vector3(
            startPos.x + d.x * follow,
            followY ? startPos.y + d.y * follow : startPos.y,
            startPos.z);
    }
}
