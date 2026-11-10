using UnityEngine;

public class SmartTrafficCar : MonoBehaviour
{
    [Header("Waypoint Settings")]
    public Transform[] waypoints;
    public float normalSpeed = 5f;
    public float rotationSpeed = 5f;
    [Tooltip("Check this if the car model is facing backward and driving in reverse.")]
    public bool reverseDirection = false; 
    private int currentWaypointIndex = 0;

    [Header("Collision & Braking")]
    public float raycastDistance = 4f;
    private float currentSpeed;

    void Start()
    {
        currentSpeed = normalSpeed;
    }

    void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        // 1. Check for obstacles ahead
        bool blocked = CheckForObstacles();

        // 2. Adjust speed based on whether the road is blocked
        if (blocked)
        {
            currentSpeed = 0f; // Stop
        }
        else
        {
            // Smoothly accelerate back to normal speed
            currentSpeed = Mathf.MoveTowards(currentSpeed, normalSpeed, Time.deltaTime * 5f);
        }

        // 3. Move even if speed is slowing down, or skip movement if completely stopped
        if (currentSpeed > 0.01f)
        {
            MoveAlongWaypoints();
        }
    }

    void MoveAlongWaypoints()
    {
        Transform target = waypoints[currentWaypointIndex];
        if (target == null) return;

        Vector3 targetPos = target.position;
        // Keep the car's height locked to its current height so it doesn't tilt or sink
        targetPos.y = transform.position.y; 

        Vector3 direction = (targetPos - transform.position).normalized;
        if (direction != Vector3.zero)
        {
            // Handle normal vs reversed model orientation
            float moveDir = reverseDirection ? -1f : 1f;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, currentSpeed * Time.deltaTime);

            // Smooth rotation towards the target
            Vector3 lookDir = reverseDirection ? -direction : direction;
            Quaternion lookRotation = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, rotationSpeed * Time.deltaTime);
        }

        // Switch to the next waypoint when close enough
        if (Vector3.Distance(transform.position, targetPos) < 1.0f)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        }
    }

    bool CheckForObstacles()
    {
        RaycastHit hit;
        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        Vector3 rayDir = reverseDirection ? -transform.forward : transform.forward;

        // Visual debug line in Scene view
        Debug.DrawRay(rayOrigin, rayDir * raycastDistance, Color.red);

        // Cast ray forward to detect traffic
        if (Physics.Raycast(rayOrigin, rayDir, out hit, raycastDistance))
        {
            SmartTrafficCar otherCar = hit.collider.GetComponentInParent<SmartTrafficCar>();

            // If it hits another car, we are blocked
            if (otherCar != null && otherCar != this)
            {
                return true;
            }
        }

        return false;
    }
}