using Unity.Cinemachine;
using UnityEngine;

// Put this on a trigger collider under the level. When the player falls into it,
// they are sent back to the last safe spot (the spawn point).
[RequireComponent(typeof(Collider2D))]
public class FallRespawn : MonoBehaviour
{
    public Transform spawnPoint;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || spawnPoint == null) return;

        Transform player = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
        Vector3 delta = spawnPoint.position - player.position;

        player.position = spawnPoint.position;
        var rb = other.attachedRigidbody;
        if (rb != null)
        {
            rb.position = spawnPoint.position;
            rb.linearVelocity = Vector2.zero;
        }

        // Tell the cameras the player teleported, so they jump with it instead of panning across the level.
        foreach (var cam in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            cam.OnTargetObjectWarped(player, delta);
    }
}
