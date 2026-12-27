using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put this on the Player. Lose() stops the controls, turns the player red,
// makes them hop and fall, then starts the level again.
public class PlayerLose : MonoBehaviour
{
    public float hopSpeed = 6f;
    public float restartDelay = 1.5f;
    public Color hitColor = new Color(1f, 0.45f, 0.45f);

    bool lost;

    public void Lose()
    {
        if (lost) return;
        lost = true;
        StartCoroutine(LoseThenRestart());
    }

    IEnumerator LoseThenRestart()
    {
        if (TryGetComponent(out PlayerController controller)) controller.enabled = false;
        if (TryGetComponent(out Animator animator)) animator.speed = 0f;
        if (TryGetComponent(out SpriteRenderer sprite)) sprite.color = hitColor;

        // No collider: the player falls through the ground and cannot collect coins or be hit again.
        foreach (var col in GetComponents<Collider2D>()) col.enabled = false;
        if (TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.up * hopSpeed;

        yield return new WaitForSeconds(restartDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
