using UnityEngine;

// Gently bobs an object up and down (used for the distant floating islands).
public class FloatBob : MonoBehaviour
{
    public float amplitude = 0.2f;
    public float speed = 0.8f;
    public float phase;

    Vector3 start;

    void Start() => start = transform.localPosition;

    void Update()
    {
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * speed + phase) * amplitude;
    }
}
