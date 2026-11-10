using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 10f; // Adjusted lower for physics
    public float turnSpeed = 100f;

    [Header("Mouse Look Settings")]
    public float mouseSensitivity = 3f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Freeze X and Z rotation so the car doesn't flip over on slopes/collisions
        rb.freezeRotation = true; 
    }

    void FixedUpdate() // Use FixedUpdate for physics
    {
        // --- 1. WASD Movement ---
        float moveInput = Input.GetAxis("Vertical") * -1; // W/S keys
        float steerInput = Input.GetAxis("Horizontal"); // A/D keys

        // Calculate move direction relative to facing direction
        Vector3 moveDir = transform.forward * moveInput * moveSpeed;
        
        // Apply velocity while keeping the current vertical velocity (gravity)
        rb.linearVelocity = new Vector3(moveDir.x, rb.linearVelocity.y, moveDir.z);

        // --- 2. Rotation ---
        float steerAmount = steerInput * turnSpeed * Time.fixedDeltaTime;
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        
        Quaternion turnOffset = Quaternion.Euler(0f, steerAmount + mouseX, 0f);
        rb.MoveRotation(rb.rotation * turnOffset);
    }
}