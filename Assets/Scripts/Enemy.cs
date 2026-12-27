using UnityEngine;

// Put this on an enemy. It floats left and right around the place where you put it,
// and turns back at walls and at the edge of the ground.
// When the Player (tag "Player") touches it, they lose one heart (see PlayerHealth).
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Enemy : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 1.5f;
    [Tooltip("How far it goes to each side of its start position.")]
    [Min(0f)] public float distance = 2f;
    public LayerMask groundLayer = 1 << 6; // "Ground"

    [Header("Floating")]
    public float bobHeight = 0.1f;
    public float bobSpeed = 3f;

    Rigidbody2D rb;
    BoxCollider2D box;
    SpriteRenderer sprite;
    Vector2 start;
    float x;
    int direction = 1;
    bool startedOverGround;

    // Runs in the editor when the script is added: a box a bit smaller than the sprite,
    // so the player is not hit by only touching the edge of the picture.
    void Reset()
    {
        box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            box.offset = sr.sprite.bounds.center;
            box.size = sr.sprite.bounds.size * 0.8f;
        }
        GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        sprite = GetComponent<SpriteRenderer>();

        rb.bodyType = RigidbodyType2D.Kinematic; // moved by this script, not by gravity
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        box.isTrigger = true;
    }

    void Start()
    {
        start = rb.position;
        x = start.x;
        startedOverGround = GroundBelow(x);

        // Make sure the player has hearts, even if nobody added the script in the scene.
        var player = GameObject.FindWithTag("Player");
        if (player != null && !player.TryGetComponent(out PlayerHealth _)) player.AddComponent<PlayerHealth>();
    }

    void FixedUpdate()
    {
        float next = x + direction * speed * Time.fixedDeltaTime;

        bool tooFar = (next - start.x) * direction > distance;
        if (tooFar || Blocked(next))
        {
            direction = -direction;
            if (sprite != null) sprite.flipX = direction < 0;
        }
        else
        {
            x = next;
        }

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        rb.MovePosition(new Vector2(x, start.y + bob));
    }

    // Is there a wall in front, or no more ground?
    bool Blocked(float nextX)
    {
        float halfWidth = box.bounds.extents.x;
        bool wall = Physics2D.Raycast(new Vector2(nextX, start.y), Vector2.right * direction, halfWidth + 0.05f, groundLayer);
        bool edge = startedOverGround && !GroundBelow(nextX + direction * halfWidth);
        return wall || edge;
    }

    bool GroundBelow(float atX)
    {
        return Physics2D.Raycast(new Vector2(atX, start.y), Vector2.down, box.bounds.extents.y + 1f, groundLayer);
    }

    // "Stay" and not "Enter": a player who is still touching the enemy after the safe time is hit again.
    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player") && other.TryGetComponent(out PlayerHealth health))
            health.TakeHit(transform.position);
    }

    // Shows the path in the Scene view when the enemy is selected.
    void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? (Vector3)start : transform.position;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(center + Vector3.left * distance, center + Vector3.right * distance);
    }
}
