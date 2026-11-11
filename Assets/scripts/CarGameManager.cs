
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Counters")]
    public int coins = 0;
    public int hearts = 0;

    [Header("UI References")]
    public TMP_Text coinCountText;
    public TMP_Text heartCountText;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;

    private bool isGameOver = false;

    public bool IsGameOver
    {
        get { return isGameOver; }
    }

    private void Awake()
    {
        // Singleton setup
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        Time.timeScale = 1f;
    }

    private void Start()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        UpdateUI();
    }

    // Collect a coin
    public void CollectCoin(bool correctWorld)
    {
        if (isGameOver) return;

        if (correctWorld)
        {
            coins++;
        }
        else
        {
            coins--;
        }

        UpdateUI();
    }

    // Collect a heart
    public void CollectHeart(bool correctWorld)
    {
        if (isGameOver) return;

        if (correctWorld)
        {
            hearts++;
        }
        else
        {
            hearts--;
        }

        UpdateUI();
    }

    // Update both counters
    private void UpdateUI()
    {
        if (coinCountText != null)
        {
            coinCountText.text = "COINS: " + coins;
        }

        if (heartCountText != null)
        {
            heartCountText.text = "HEARTS: " + hearts;
        }
    }

    // Game Over
    public void GameOver()
    {
        if (isGameOver) return;

        isGameOver = true;

        Debug.Log("GAME OVER!");

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Time.timeScale = 0f;
    }

    // Restart game
    public void RestartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }
}
