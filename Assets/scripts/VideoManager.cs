
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.IO;

public class VideoManager : MonoBehaviour
{
    [Header("Video Player")]
    public VideoPlayer videoPlayer;

    [Header("Video File Names")]
    public string video1 = "Scene1.mp4";
    public string video2 = "Scene2.mp4";
    public string video3Part1 = "Scene3Part1.mp4";
    public string video3Part2 = "Scene3Part2.mp4";
    public string video4 = "Scene4.mp4";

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
    private bool playingLoopingVideo = false;

    private AudioClip pendingVoiceOver;
    private bool pendingVoiceLoop;

    private void Start()
    {
        // Find or create AudioSource
        if (voiceOverSource == null)
        {
            voiceOverSource = GetComponent<AudioSource>();

            if (voiceOverSource == null)
                voiceOverSource = gameObject.AddComponent<AudioSource>();
        }

        // Configure Video Player
        videoPlayer.source = VideoSource.Url;
        videoPlayer.playOnAwake = false;

        // Hide buttons initially
        nextButton.gameObject.SetActive(false);
        playButton.gameObject.SetActive(false);

        // Subscribe to events
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.errorReceived += OnVideoError;

        // Button listeners
        nextButton.onClick.AddListener(NextSlide);
        playButton.onClick.AddListener(PlayPressed);

        // Start first video
        PlayVideo(video1, voiceOver1, false, false);
    }

    // Play video using StreamingAssets URL
    private void PlayVideo(
        string videoFile,
        AudioClip voiceOver,
        bool loopVideo,
        bool loopVoiceOver)
    {
        videoFinished = false;
        playingLoopingVideo = loopVideo;

        // Hide buttons
        nextButton.gameObject.SetActive(false);
        playButton.gameObject.SetActive(false);

        // Stop previous playback
        videoPlayer.Stop();
        voiceOverSource.Stop();

        // Store voice-over
        pendingVoiceOver = voiceOver;
        pendingVoiceLoop = loopVoiceOver;

        // Configure looping
        videoPlayer.isLooping = loopVideo;

        // Construct video path
        string videoPath = Path.Combine(
            Application.streamingAssetsPath,
            videoFile
        );

#if UNITY_EDITOR
    videoPlayer.url = videoPath.Replace("\\", "/");
#elif UNITY_WEBGL
    videoPlayer.url = videoPath.Replace("\\", "/");
#else
    videoPlayer.url = videoPath.Replace("\\", "/");
#endif

        Debug.Log("Preparing video: " + videoPlayer.url);

        // Prepare video before playing
        videoPlayer.Prepare();
    }

    // Called when video is prepared
    private void OnVideoPrepared(VideoPlayer vp)
    {
        Debug.Log("Video prepared successfully: " + vp.url);

        vp.Play();

        // Play corresponding voice-over
        if (pendingVoiceOver != null)
        {
            voiceOverSource.clip = pendingVoiceOver;
            voiceOverSource.loop = pendingVoiceLoop;
            voiceOverSource.Play();
        }
    }

    // Called when video finishes
    private void OnVideoFinished(VideoPlayer vp)
    {
        // Ignore completion of looping video
        if (playingLoopingVideo)
            return;

        Debug.Log("Video finished. Current slide: " + currentSlide);

        // SLIDE 1
        if (currentSlide == 0)
        {
            voiceOverSource.Stop();

            videoFinished = true;
            nextButton.gameObject.SetActive(true);
        }

        // SLIDE 2
        else if (currentSlide == 1)
        {
            voiceOverSource.Stop();

            videoFinished = true;
            nextButton.gameObject.SetActive(true);
        }

        // SLIDE 3 - FIRST PART FINISHED
        else if (currentSlide == 2)
        {
            voiceOverSource.Stop();

            // Start second part and loop it
            PlayVideo(
                video3Part2,
                voiceOver3Part2,
                true,
                true
            );

            // Allow moving to next slide
            videoFinished = true;
            nextButton.gameObject.SetActive(true);
        }

        // SLIDE 4
        else if (currentSlide == 3)
        {
            voiceOverSource.Stop();

            videoFinished = true;
            playButton.gameObject.SetActive(true);
        }
    }

    // Move to next slide
    public void NextSlide()
    {
        if (!videoFinished)
            return;

        videoFinished = false;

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

    // Load next scene
    public void PlayPressed()
    {
        if (!videoFinished)
            return;

        playButton.gameObject.SetActive(false);

        voiceOverSource.Stop();
        videoPlayer.Stop();

        SceneManager.LoadScene(nextSceneName);
    }

    // Video error handler
    private void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError(
            "Video Player Error: " + message +
            "\nVideo URL: " + vp.url
        );
    }

    // Unsubscribe events
    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.errorReceived -= OnVideoError;
        }

        if (nextButton != null)
            nextButton.onClick.RemoveListener(NextSlide);

        if (playButton != null)
            playButton.onClick.RemoveListener(PlayPressed);
    }
}
