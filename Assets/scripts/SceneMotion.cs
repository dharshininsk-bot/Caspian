
using UnityEngine;

public class SceneMotion : MonoBehaviour
{
    public float moveAmount = 0.25f;
    public float moveSpeed = 0.7f;

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        float movement =
            Mathf.Sin(Time.time * moveSpeed) * moveAmount;

        transform.position = startPosition +
            new Vector3(movement, 0, 0);
    }
}
