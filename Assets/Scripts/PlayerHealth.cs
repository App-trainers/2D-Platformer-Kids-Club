using System.Collections;
using UnityEngine;

// Put this on the Player. Every hit takes one heart, pushes the player away and makes them
// blink: while blinking they cannot be hit. With no hearts left, PlayerLose restarts the level.
public class PlayerHealth : MonoBehaviour
{
    [Min(1)] public int maxHearts = 3;

    [Header("After a hit")]
    public float safeTime = 1.5f;
    public Vector2 pushSpeed = new Vector2(4f, 4f);
    [Tooltip("How long the player cannot move after a hit.")]
    public float pushTime = 0.3f;

    public int Hearts { get; private set; }

    bool safe;
    HeartsUI ui;

    void Start()
    {
        Hearts = maxHearts;
        ui = HeartsUI.Create(maxHearts);
    }

    // `from` is the position of what hit the player: they are pushed to the other side.
    public void TakeHit(Vector2 from)
    {
        if (safe || Hearts <= 0) return;

        Hearts--;
        if (ui != null) ui.Show(Hearts);

        if (Hearts > 0)
        {
            StartCoroutine(PushAndBlink(from));
            return;
        }

        if (!TryGetComponent(out PlayerLose lose)) lose = gameObject.AddComponent<PlayerLose>();
        lose.Lose();
    }

    IEnumerator PushAndBlink(Vector2 from)
    {
        safe = true;
        var controller = GetComponent<PlayerController>();
        var sprite = GetComponent<SpriteRenderer>();

        // The controller sets the speed every frame, so it must be off during the push.
        if (controller != null) controller.enabled = false;
        if (TryGetComponent(out Rigidbody2D rb))
        {
            float side = transform.position.x < from.x ? -1f : 1f;
            rb.linearVelocity = new Vector2(side * pushSpeed.x, pushSpeed.y);
        }

        for (float time = 0f; time < safeTime; time += Time.deltaTime)
        {
            if (controller != null && time >= pushTime) controller.enabled = true;
            if (sprite != null) SetAlpha(sprite, Mathf.Repeat(time, 0.2f) < 0.1f ? 0.35f : 1f);
            yield return null;
        }

        if (controller != null) controller.enabled = true;
        if (sprite != null) SetAlpha(sprite, 1f);
        safe = false;
    }

    static void SetAlpha(SpriteRenderer sprite, float alpha)
    {
        Color c = sprite.color;
        c.a = alpha;
        sprite.color = c;
    }
}
