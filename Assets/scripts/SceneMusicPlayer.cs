using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SceneMusicPlayer : MonoBehaviour
{
    [Header("Audio Settings")]
    [Tooltip("Drag and drop your MP3 file here")]
    public AudioClip backgroundMusic;

    [Range(0f, 1f)]
    public float volume = 0.5f;

    public bool loop = true;
    public bool playOnStart = true;

    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        // Configure AudioSource for whole-scene (2D) playback
        audioSource.clip = backgroundMusic;
        audioSource.volume = volume;
        audioSource.loop = loop;
        audioSource.spatialBlend = 0f; // 0 = 2D sound (heard equally everywhere in the scene)
        audioSource.playOnAwake = false;
    }

    void Start()
    {
        if (playOnStart && backgroundMusic != null)
        {
            audioSource.Play();
        }
    }

    // Optional helper methods you can call from other scripts or UI buttons
    public void PlayMusic() => audioSource.Play();
    public void PauseMusic() => audioSource.Pause();
    public void StopMusic() => audioSource.Stop();
}