
using UnityEngine;

public class Collectible : MonoBehaviour
{
    public bool isHeart = false;

    private bool collected = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player"))
            return;

        WorldSwitch playerWorld =
            other.GetComponent<WorldSwitch>();

        if (playerWorld == null)
        {
            Debug.LogError("WorldSwitch not found on PlayerCar!");
            return;
        }

        collected = true;

        bool correctWorld = isHeart
            ? !playerWorld.isDay
            : playerWorld.isDay;

        if (!correctWorld)
        {
            Debug.Log("WRONG COLLECTIBLE! GAME OVER!");

            GameManager.Instance.GameOver();

            Destroy(gameObject);
            return;
        }

        // Correct collection
        if (isHeart)
        {
            GameManager.Instance.CollectHeart(true);
        }
        else
        {
            GameManager.Instance.CollectCoin(true);
        }

        // Increase both background and collectible speed
        EndlessBackground.IncreaseSpeed();

        Debug.Log("Correct collection! Speed increased.");

        Destroy(gameObject);
    }
}
