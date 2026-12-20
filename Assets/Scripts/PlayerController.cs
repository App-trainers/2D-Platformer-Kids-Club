using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 6.5f;   // hold Shift to run
    public float jumpForce = 10f;

    [Header("Ground check")]
    public Transform groundCheck;
    public LayerMask groundLayer;
    public float groundCheckRadius = 0.2f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private bool isGrounded;

    // Animator parameters (see Assets/Sprits/Player/Player.controller)
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("Grounded");
    static readonly int VelocityYHash = Animator.StringToHash("VelocityY");

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float move = 0;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move = -1;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move = 1;

        if (move < 0) spriteRenderer.flipX = true;
        if (move > 0) spriteRenderer.flipX = false;

        bool running = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        float speed = running ? runSpeed : walkSpeed;
        rb.linearVelocity = new Vector2(move * speed, rb.linearVelocity.y);

        // Only grounded when touching ground and not still moving up from a jump,
        // so the Jump animation starts on the very first frame of the jump.
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer)
                     && rb.linearVelocity.y <= 0.1f;

        if ((kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) && isGrounded)
        {
            // Same as an impulse of jumpForce, but applied now: same jump height every time,
            // and the ground check sees the upward speed on the next frame (no animation flicker).
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce / rb.mass);
            isGrounded = false;
        }

        if (animator != null)
        {
            animator.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
            animator.SetBool(GroundedHash, isGrounded);
            animator.SetFloat(VelocityYHash, rb.linearVelocity.y);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
