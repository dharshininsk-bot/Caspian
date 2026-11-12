using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Sound Effects")]
    public AudioClip appleCollectClip;
    public AudioClip spikeHitClip;
    public AudioClip frogLandClip;

    private AudioSource audioSource;

    void Awake()
    {
        // Set up Singleton so any script can easily play sounds
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        audioSource = GetComponent<AudioSource>();
    }

    public void PlayAppleCollect()
    {
        if (appleCollectClip != null)
            audioSource.PlayOneShot(appleCollectClip);
    }

    public void PlaySpikeHit()
    {
        if (spikeHitClip != null)
            audioSource.PlayOneShot(spikeHitClip);
    }

    public void PlayFrogLand()
    {
        if (frogLandClip != null)
            audioSource.PlayOneShot(frogLandClip);
    }
}