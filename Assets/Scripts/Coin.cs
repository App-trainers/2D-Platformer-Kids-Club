using UnityEngine;

// Put this on every coin. The coin needs a Collider2D with "Is Trigger" checked.
// When the Player (tag "Player") touches it, it plays a sound and flies to the coins text on the UI.
public class Coin : MonoBehaviour
{
    public int value = 1;

    [Header("Sound")]
    public AudioClip collectSound;
    [Range(0f, 1f)] public float volume = 1f;

    bool collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;

        collected = true;
        if (CoinManager.Instance != null)
            CoinManager.Instance.AddCoins(value, GetComponent<SpriteRenderer>());

        // Play at the camera so the sound is full volume (the coin itself is destroyed right away).
        if (collectSound != null)
        {
            Vector3 pos = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(collectSound, pos, volume);
        }

        Destroy(gameObject);
    }
}
