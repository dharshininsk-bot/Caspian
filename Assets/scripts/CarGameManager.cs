
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Counters & Score")]
    public int coins = 0;
    public int hearts = 0;
    public int score = 0;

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

    // Collect a coin (Points scaled by central Spirit)
    public void CollectCoin(bool correctWorld)
    {
        if (isGameOver) return;

        if (correctWorld)
        {
            coins++;
            float spiritMultiplier = MoneyManager.Instance != null ? Mathf.Max(0.2f, MoneyManager.Instance.CurrentSpirit / 100f) : 1f;
            int pointsEarned = Mathf.RoundToInt(10 * spiritMultiplier);
            score += pointsEarned;

            // Playing games restores a bit of mental health
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddSpirit(1.5f);
            }
        }
        else
        {
            coins--;
            score = Mathf.Max(0, score - 5);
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
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.AddSpirit(2f);
            }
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
            float spiritMultiplier = MoneyManager.Instance != null ? (MoneyManager.Instance.CurrentSpirit / 100f) : 1f;
            coinCountText.text = $"COINS: {coins}  |  SCORE: {score} (x{spiritMultiplier:F1} Spirit)";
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

        // Award spirit from final score (score * 1 per point)
        if (MoneyManager.Instance != null && score > 0)
        {
            MoneyManager.Instance.AddSpiritFromGame(score);
        }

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

    public void GoHome()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("worldNew");
    }

    private void OnGUI()
    {
        if (isGameOver)
        {
            GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
            btnStyle.fontSize = 20;
            btnStyle.fontStyle = FontStyle.Bold;

            float cx = Screen.width / 2f;
            float cy = Screen.height / 2f;

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f, 1f);
            if (GUI.Button(new Rect(cx - 120, cy + 40, 240, 48), "Play Again", btnStyle))
            {
                RestartGame();
            }

            GUI.backgroundColor = new Color(0.25f, 0.55f, 0.85f, 1f);
            if (GUI.Button(new Rect(cx - 120, cy + 100, 240, 48), "Go to Home", btnStyle))
            {
                GoHome();
            }
        }
    }
}
