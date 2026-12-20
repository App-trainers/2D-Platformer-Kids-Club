using UnityEngine;

// Plays the background music in a loop for the whole level.
public class BackgroundMusic : MonoBehaviour
{
    public AudioClip music;
    [Range(0f, 1f)] public float volume = 0.5f;

    AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();

        source.clip = music;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D sound: same volume everywhere
        source.volume = volume;

        if (music != null) source.Play();
    }

    void OnValidate()
    {
        if (source != null) source.volume = volume;
    }
}
