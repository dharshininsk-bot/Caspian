
using UnityEngine;

public class EndlessBackground : MonoBehaviour
{
    [Header("Background Segments")]
    public Transform segment1;
    public Transform segment2;
    public SpriteRenderer segment1Day;

    [Header("Speed Settings")]
    public float startingSpeed = 5f;
    public float speedIncrease = 1f;
    public float maximumSpeed = 16f;

    public static float CurrentSpeed { get; private set; }

    private static EndlessBackground Instance;

    private float segmentWidth;
    private Camera mainCamera;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        mainCamera = Camera.main;

        if (segment1 == null || segment2 == null ||
            segment1Day == null || mainCamera == null)
        {
            Debug.LogError("Background references are missing!");
            enabled = false;
            return;
        }

        // Set initial speed
        CurrentSpeed = startingSpeed;

        // Get background width
        segmentWidth = segment1Day.bounds.size.x;

        // Position second segment immediately after first
        segment2.position = new Vector3(
            segment1.position.x + segmentWidth,
            segment1.position.y,
            segment1.position.z
        );
    }

    void Update()
    {
        float movement = CurrentSpeed * Time.deltaTime;

        // Move both background segments
        segment1.position += Vector3.left * movement;
        segment2.position += Vector3.left * movement;

        float cameraLeft = mainCamera.transform.position.x -
            mainCamera.orthographicSize * mainCamera.aspect;

        // Recycle first segment
        if (segment1Day.bounds.max.x < cameraLeft)
        {
            segment1.position = new Vector3(
                segment2.position.x + segmentWidth,
                segment1.position.y,
                segment1.position.z
            );
        }

        // Recycle second segment
        SpriteRenderer secondDay =
            segment2.GetComponentInChildren<SpriteRenderer>();

        if (secondDay != null &&
            secondDay.bounds.max.x < cameraLeft)
        {
            segment2.position = new Vector3(
                segment1.position.x + segmentWidth,
                segment2.position.y,
                segment2.position.z
            );
        }
    }

    // Call this whenever the player collects a correct collectible
    public static void IncreaseSpeed()
    {
        if (Instance == null) return;

        CurrentSpeed = Mathf.Min(
            CurrentSpeed + Instance.speedIncrease,
            Instance.maximumSpeed
        );

        Debug.Log("New Game Speed: " + CurrentSpeed);
    }
}
