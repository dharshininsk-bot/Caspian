
using UnityEngine;

public class StartScreenController : MonoBehaviour
{
    [Header("Instruction Screen")]
    public GameObject instructionScreen;

    [Header("Gameplay Objects")]
    public EndlessBackground endlessBackground;
    public CollectibleSpawner collectibleSpawner;
    public WorldSwitch worldSwitch;

    private bool gameStarted = false;

    void Start()
    {
        instructionScreen.SetActive(true);

        if (endlessBackground != null)
            endlessBackground.enabled = false;

        if (collectibleSpawner != null)
            collectibleSpawner.enabled = false;

        if (worldSwitch != null)
            worldSwitch.enabled = false;
    }

    void Update()
    {
        if (!gameStarted && Input.GetKeyDown(KeyCode.Space))
        {
            StartGame();
        }
    }

    void StartGame()
    {
        gameStarted = true;

        instructionScreen.SetActive(false);

        if (endlessBackground != null)
            endlessBackground.enabled = true;

        if (collectibleSpawner != null)
            collectibleSpawner.enabled = true;

        if (worldSwitch != null)
            worldSwitch.enabled = true;

        Debug.Log("GAME STARTED!");
    }
}
