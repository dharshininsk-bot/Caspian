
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
            coinCountText.text = $"COINS: {coins}";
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

        // Award spirit: number of hearts + number of coins collected
        int spiritToAdd = Mathf.Max(0, hearts + coins);
        if (MoneyManager.Instance != null && spiritToAdd > 0)
        {
            MoneyManager.Instance.AddSpiritFromGame(spiritToAdd);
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
            GUIStyle infoStyle = new GUIStyle(GUI.skin.label);
            infoStyle.fontSize = 20;
            infoStyle.fontStyle = FontStyle.Bold;
            infoStyle.alignment = TextAnchor.MiddleCenter;
            infoStyle.normal.textColor = Color.white;

            float cx = Screen.width / 2f;
            float cy = Screen.height / 2f;

            int spiritEarned = Mathf.Max(0, hearts + coins);
            GUI.Label(new Rect(cx - 250, cy - 25, 500, 35), $"Spirit Gained: +{spiritEarned} (Hearts: {hearts} + Coins: {coins})", infoStyle);

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
            btnStyle.fontSize = 20;
            btnStyle.fontStyle = FontStyle.Bold;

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
