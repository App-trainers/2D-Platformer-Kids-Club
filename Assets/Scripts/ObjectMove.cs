using UnityEngine;

public class ObjectMove : MonoBehaviour
{
    [Header("preparation")]
    [SerializeField] private float speed = 3f;
    [SerializeField] private float maxAngle = 45f;

    private void Update()
    {
        float angle = Mathf.PingPong(Time.time * speed * maxAngle, maxAngle * 2f) - maxAngle; // Calculate the angle based on time and speed
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}