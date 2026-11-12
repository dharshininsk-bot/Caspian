
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class VideoManager : MonoBehaviour
{
    [Header("Video Player")]
    public VideoPlayer videoPlayer;

    [Header("Video Clips")]
    public VideoClip video1;
    public VideoClip video2;
    public VideoClip video3Part1;
    public VideoClip video3Part2;
    public VideoClip video4;

    [Header("Voice Over Clips")]
    public AudioSource voiceOverSource;

    public AudioClip voiceOver1;
    public AudioClip voiceOver2;
    public AudioClip voiceOver3Part1;
    public AudioClip voiceOver3Part2;
    public AudioClip voiceOver4;

    [Header("UI Buttons")]
    public Button nextButton;
    public Button playButton;

    [Header("Scene Settings")]
    public string nextSceneName;

    private int currentSlide = 0;
    private bool videoFinished = false;

    private void Start()
    {
        // Automatically find or create AudioSource
        if (voiceOverSource == null)
        {
            voiceOverSource = GetComponent<AudioSource>();

            if (voiceOverSource == null)
            {
                voiceOverSource = gameObject.AddComponent<AudioSource>();
            }
        }

        // Hide buttons initially
        nextButton.gameObject.SetActive(false);
        playButton.gameObject.SetActive(false);

        // Subscribe to video completion event
        videoPlayer.loopPointReached += OnVideoFinished;

        // Add button listeners
        nextButton.onClick.AddListener(NextSlide);
        playButton.onClick.AddListener(PlayPressed);

        // Start Slide 1
        PlayVideo(video1, voiceOver1, false, false);
    }

    // Play video and corresponding voice-over
    private void PlayVideo(
        VideoClip video,
        AudioClip voiceOver,
        bool loopVideo,
        bool loopVoiceOver)
    {
        videoFinished = false;

        // Hide both buttons while video plays
        nextButton.gameObject.SetActive(false);
        playButton.gameObject.SetActive(false);

        // Stop previous video and audio
        videoPlayer.Stop();
        voiceOverSource.Stop();

        // Configure video
        videoPlayer.clip = video;
        videoPlayer.isLooping = loopVideo;

        // Configure voice-over
        voiceOverSource.clip = voiceOver;
        voiceOverSource.loop = loopVoiceOver;

        // Play video
        videoPlayer.Play();

        // Play voice-over if assigned
        if (voiceOver != null)
        {
            voiceOverSource.Play();
        }
    }

    // Called automatically when a video finishes
    private void OnVideoFinished(VideoPlayer vp)
    {
        Debug.Log("Video finished. Current slide: " + currentSlide);

        // SLIDE 1
        if (currentSlide == 0)
        {
            voiceOverSource.Stop();

            videoFinished = true;

            // Show Next button
            nextButton.gameObject.SetActive(true);
        }

        // SLIDE 2
        else if (currentSlide == 1)
        {
            voiceOverSource.Stop();

            videoFinished = true;

            // Show Next button
            nextButton.gameObject.SetActive(true);
        }

        // SLIDE 3 - FIRST PART FINISHED
        else if (currentSlide == 2)
        {
            // Stop first voice-over
            voiceOverSource.Stop();

            // Start second video and loop forever
            PlayVideo(
                video3Part2,
                voiceOver3Part2,
                true,
                true
            );

            // Show Next button
            videoFinished = true;
            nextButton.gameObject.SetActive(true);
        }

        // SLIDE 4
        else if (currentSlide == 3)
        {
            voiceOverSource.Stop();

            videoFinished = true;

            // Show Play button
            playButton.gameObject.SetActive(true);
        }
    }

    // Move to next slide
    public void NextSlide()
    {
        if (!videoFinished)
            return;

        videoFinished = false;

        // Hide Next button
        nextButton.gameObject.SetActive(false);

        currentSlide++;

        switch (currentSlide)
        {
            // SLIDE 2
            case 1:
                PlayVideo(
                    video2,
                    voiceOver2,
                    false,
                    false
                );
                break;

            // SLIDE 3 - FIRST PART
            case 2:
                PlayVideo(
                    video3Part1,
                    voiceOver3Part1,
                    false,
                    false
                );
                break;

            // SLIDE 4
            case 3:
                PlayVideo(
                    video4,
                    voiceOver4,
                    false,
                    false
                );
                break;
        }
    }

    // Load next scene when Play is clicked
    public void PlayPressed()
    {
        if (!videoFinished)
            return;

        // Hide Play button
        playButton.gameObject.SetActive(false);

        // Stop voice-over
        voiceOverSource.Stop();

        // Load destination scene
        SceneManager.LoadScene(nextSceneName);
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;

        if (nextButton != null)
            nextButton.onClick.RemoveListener(NextSlide);

        if (playButton != null)
            playButton.onClick.RemoveListener(PlayPressed);
    }
}
