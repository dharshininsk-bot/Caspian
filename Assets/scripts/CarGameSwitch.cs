
using UnityEngine;

public class WorldSwitch : MonoBehaviour
{
    public float switchSpeed = 12f;

    public bool isDay = true;

    private Vector3 dayPosition;
    private Vector3 nightPosition;

    private Quaternion dayRotation;
    private Quaternion nightRotation;

    void Start()
    {
        dayPosition = new Vector3(0f, 2f, 0f);
        nightPosition = new Vector3(0f, 0.72f, 0f);

        dayRotation = Quaternion.Euler(0f, 180f, 0f);
        nightRotation = Quaternion.Euler(0f, 0f, 180f);

        ApplyState(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            isDay = !isDay;
            ApplyState(isDay);
        }

        transform.position = Vector3.Lerp(
            transform.position,
            isDay ? dayPosition : nightPosition,
            switchSpeed * Time.deltaTime
        );

        transform.rotation = Quaternion.Lerp(
            transform.rotation,
            isDay ? dayRotation : nightRotation,
            switchSpeed * Time.deltaTime
        );
    }

    void ApplyState(bool day)
    {
        transform.position = day ? dayPosition : nightPosition;
        transform.rotation = day ? dayRotation : nightRotation;
    }
}
