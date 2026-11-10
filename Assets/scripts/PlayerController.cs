using UnityEngine;

/// <summary>
/// Controls the pixel-art frog player for the 2D side-scrolling endless runner in 3D physics.
/// Handles jumping, grounded detection, locking Z/X positions, and collision/trigger interactions.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class PlayerController : MonoBehaviour
{
    [Header("Jump Settings")]
    [Tooltip("Upward impulse applied when jumping.")]
    public float jumpForce = 4.5f;

    [Header("Ground Detection")]
    [Tooltip("Tag of ground platforms.")]
    public string groundTag = "Ground";

    [Header("Collectibles & Obstacles Tags")]
    public string appleTag = "Apple";
    public string spikeTag = "Spike";

    private Rigidbody rb;
    private bool isGrounded = true;
    private float startX;
    private float startZ;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        startX = transform.position.x;
        startZ = transform.position.z;

        // Ensure 3D physics doesn't tilt or slide the frog off the gameplay plane
        rb.constraints = RigidbodyConstraints.FreezePositionX | 
                         RigidbodyConstraints.FreezePositionZ | 
                         RigidbodyConstraints.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        if (EndlessRunner.gameOver)
            return;

        // Jump when Space is pressed and player is grounded
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            Jump();
        }
    }

    void LateUpdate()
    {
        // Enforce horizontal and depth lock so the frog stays in its fixed running position
        Vector3 pos = transform.position;
        pos.x = startX;
        pos.z = startZ;
        transform.position = pos;
    }

    void Jump()
    {
        // Reset vertical linear velocity before applying jump impulse for consistent jump height
        Vector3 vel = rb.linearVelocity;
        vel.y = 0f;
        rb.linearVelocity = vel;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        isGrounded = false;
    }

    void OnCollisionEnter(Collision collision)
    {
        // Check if landing on ground
        if (collision.gameObject.CompareTag(groundTag))
        {
            foreach (ContactPoint contact in collision.contacts)
            {
                // Verify contact is from below (normal pointing mostly upward)
                if (contact.normal.y > 0.4f)
                {
                    isGrounded = true;
                    break;
                }
            }
        }

        // Fallback for non-trigger obstacles/collectibles
        HandleInteraction(collision.gameObject);
    }

    void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag(groundTag))
        {
            foreach (ContactPoint contact in collision.contacts)
            {
                if (contact.normal.y > 0.4f)
                {
                    isGrounded = true;
                    break;
                }
            }
        }
    }

    void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag(groundTag))
        {
            isGrounded = false;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        HandleInteraction(other.gameObject);
    }

    void HandleInteraction(GameObject obj)
    {
        if (EndlessRunner.gameOver)
            return;

        bool isApple = obj.CompareTag(appleTag) || 
                       (obj.transform.parent != null && obj.transform.parent.CompareTag(appleTag));

        bool isSpike = obj.CompareTag(spikeTag) || 
                       (obj.transform.parent != null && obj.transform.parent.CompareTag(spikeTag));

        if (isApple)
        {
            EndlessRunner.AddScore();
            GameObject target = (obj.transform.parent != null && obj.transform.parent.CompareTag(appleTag))
                                ? obj.transform.parent.gameObject
                                : obj;
            Destroy(target);
        }
        else if (isSpike)
        {
            EndlessRunner.EndGame();
        }
    }
}
