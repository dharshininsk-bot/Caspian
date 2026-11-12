using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement; // Required for loading scenes

public class ShopManager : MonoBehaviour
{
    [Header("Currency & Stats")]
    public int playerMoney = 1000;              // Starting money
    public int itemCost = 100;                  // Cost per item
    public int playerSpirit = 0;                // Spirit stat
    public int spiritIncreaseAmount = 10;       // How much spirit increases per purchase

    [Header("Max Stats (for Sliders)")]
    public float maxMoney = 1000f;              // Maximum money for slider scaling
    public float maxSpirit = 100f;              // Maximum spirit for slider scaling
    public float criticalThresholdPercent = 0.2f; // 20% or lower turns red

    [Header("UI References (Text)")]
    public TextMeshProUGUI moneyText;           // Top-left shop money display
    public TextMeshProUGUI statsMoneyText;      // Money text inside the stats canvas
    public TextMeshProUGUI statsSpiritText;     // Spirit text inside the stats canvas

    [Header("UI References (Sliders)")]
    public Slider moneySlider;                  // Money slider on stats canvas
    public Slider spiritSlider;                 // Spirit slider on stats canvas

    [Header("Canvas References")]
    public GameObject buyAssetsCanvas;          // "Buy-assets" canvas
    public GameObject buyedCanvas;              // "Buyed" canvas (item bought / insufficient funds)
    public GameObject statsCanvas;              // "Buyed (1)" canvas (Money and Spirit stats)

    [Header("Buyed Canvas UI")]
    public Image displayedItemImage;            // The UI Image component in Buyed canvas
    public UnityEngine.UI.Button playButton;    // The Play button in the Buyed canvas (hide when no money)

    // Tracks the last item clicked/bought to determine which scene to load
    private string currentItemName = "";

    private void OnEnable()
    {
        MoneyManager.OnMoneyChanged += HandleMoneyChanged;
        MoneyManager.OnSpiritChanged += HandleSpiritChanged;
    }

    private void OnDisable()
    {
        MoneyManager.OnMoneyChanged -= HandleMoneyChanged;
        MoneyManager.OnSpiritChanged -= HandleSpiritChanged;
    }

    private void HandleMoneyChanged(float newMoney)
    {
        playerMoney = Mathf.RoundToInt(newMoney);
        UpdateUI();
    }

    private void HandleSpiritChanged(float newSpirit)
    {
        playerSpirit = Mathf.RoundToInt(newSpirit);
        UpdateUI();
    }

    void Start()
    {
        if (MoneyManager.Instance != null)
        {
            playerMoney = Mathf.RoundToInt(MoneyManager.Instance.CurrentMoney);
            playerSpirit = Mathf.RoundToInt(MoneyManager.Instance.CurrentSpirit);
            itemCost = Mathf.RoundToInt(MoneyManager.Instance.GetCurrentGameCost());
        }
        UpdateUI();
        
        // Initial canvas setup
        if (buyAssetsCanvas != null) buyAssetsCanvas.SetActive(true);
        if (buyedCanvas != null) buyedCanvas.SetActive(false);
        if (statsCanvas != null) statsCanvas.SetActive(false);
    }

    // Called when clicking an item button in the shop
    // Called when clicking an item button in the shop
    public void BuyItem(string itemName)
    {
        // Remember which item was selected/purchased
        currentItemName = itemName;

        if (MoneyManager.Instance != null)
        {
            itemCost = Mathf.RoundToInt(MoneyManager.Instance.GetCurrentGameCost());
        }

        bool hasFunds = MoneyManager.Instance != null 
            ? MoneyManager.Instance.HasEnoughMoney(itemCost) 
            : (playerMoney >= itemCost);

        if (hasFunds)
        {
            // Sufficient funds
            if (MoneyManager.Instance != null)
            {
                MoneyManager.Instance.SpendMoney(itemCost);
                MoneyManager.Instance.AddSpirit(spiritIncreaseAmount);
                playerMoney = Mathf.RoundToInt(MoneyManager.Instance.CurrentMoney);
                playerSpirit = Mathf.RoundToInt(MoneyManager.Instance.CurrentSpirit);
            }
            else
            {
                playerMoney -= itemCost;
                playerSpirit += spiritIncreaseAmount;
            }
            UpdateUI();

            // Enable the Play button since funds are sufficient
            if (playButton != null)
            {
                playButton.interactable = true; 
                // Alternatively, if you want to completely hide it instead of just disabling:
                // playButton.gameObject.SetActive(true);
            }

            // Load requested item sprite
            Sprite itemSprite = Resources.Load<Sprite>(itemName);
            if (displayedItemImage != null)
            {
                if (itemSprite != null)
                {
                    displayedItemImage.gameObject.SetActive(true);
                    displayedItemImage.sprite = itemSprite;
                }
                else
                {
                    Debug.LogWarning("Sprite not found in Resources folder for: " + itemName);
                }
            }
        }
        else
        {
            // Not enough money -> Show noMoney sprite
            Debug.Log("Not enough money!");

            // Disable the Play button since they cannot afford it
            if (playButton != null)
            {
                playButton.interactable = false;
                // Alternatively, if you want to completely hide it:
                // playButton.gameObject.SetActive(false);
            }

            Sprite noMoneySprite = Resources.Load<Sprite>("noMoney");
            if (displayedItemImage != null)
            {
                if (noMoneySprite != null)
                {
                    displayedItemImage.gameObject.SetActive(true);
                    displayedItemImage.sprite = noMoneySprite;
                }
            }
        }

        // Switch to Buyed canvas
        if (buyAssetsCanvas != null) buyAssetsCanvas.SetActive(false);
        if (statsCanvas != null) statsCanvas.SetActive(false);
        if (buyedCanvas != null) buyedCanvas.SetActive(true);
    }
    // Called when clicking the blue money/spirit button at the bottom right
    public void OpenStatsCanvas()
    {
        if (MoneyManager.Instance != null)
        {
            playerMoney = Mathf.RoundToInt(MoneyManager.Instance.CurrentMoney);
        }
        UpdateUI();
        if (buyAssetsCanvas != null) buyAssetsCanvas.SetActive(false);
        if (buyedCanvas != null) buyedCanvas.SetActive(false);
        if (statsCanvas != null) statsCanvas.SetActive(true);
    }

    // Called when clicking the Back button to return to the shop
    public void ReturnToShop()
    {
        if (buyedCanvas != null) buyedCanvas.SetActive(false);
        if (statsCanvas != null) statsCanvas.SetActive(false);
        if (buyAssetsCanvas != null) buyAssetsCanvas.SetActive(true);
    }

    // Called when clicking the Play button in the Buyed canvas
    public void PlayGame()
    {
        Debug.Log("Button Clicked");
        // Switch based on the item name passed when the button was clicked
        switch (currentItemName)
        {
            case "console": // Replace with your actual item 1 name
                SceneManager.LoadScene("Platformer");
                break;
            case "ticket": // Replace with your actual item 2 name
                SceneManager.LoadScene("Sea");
                break;
            case "cpu": // Replace with your actual item 3 name
                SceneManager.LoadScene("CarGame");
                break;
            case "Item4": // Replace with your actual item 4 name
                SceneManager.LoadScene("SceneFour");
                break;
            case "Item5": // Replace with your actual item 5 name
                SceneManager.LoadScene("SceneFive");
                break;
            case "Item6": // Replace with your actual item 6 name
                SceneManager.LoadScene("SceneSix");
                break;
            default:
                Debug.LogWarning("No scene mapped for item: " + currentItemName);
                break;
        }
    }

    void UpdateUI()
    {
        if (MoneyManager.Instance != null)
        {
            playerMoney = Mathf.RoundToInt(MoneyManager.Instance.CurrentMoney);
            playerSpirit = Mathf.RoundToInt(MoneyManager.Instance.CurrentSpirit);
            itemCost = Mathf.RoundToInt(MoneyManager.Instance.GetCurrentGameCost());
        }

        // Top-left shop money text
        if (moneyText != null)
        {
            moneyText.text = $"Money: AU {playerMoney} (Cost: AU {itemCost})";
        }

        // Stats canvas texts (Buyed (1))
        if (statsMoneyText != null)
        {
            statsMoneyText.text = "" + playerMoney;
        }
        if (statsSpiritText != null)
        {
            statsSpiritText.text = "" + playerSpirit;
        }

        // Update Money Slider & Color
        if (moneySlider != null)
        {
            if (playerMoney > maxMoney) maxMoney = playerMoney;
            moneySlider.maxValue = maxMoney;
            moneySlider.value = playerMoney;
            float moneyRatio = maxMoney > 0f ? (float)playerMoney / maxMoney : 0f;
            SetSliderColor(moneySlider, moneyRatio <= criticalThresholdPercent);
        }

        // Update Spirit Slider & Color
        if (spiritSlider != null)
        {
            spiritSlider.maxValue = maxSpirit;
            spiritSlider.value = playerSpirit;
            float spiritRatio = (float)playerSpirit / maxSpirit;
            SetSliderColor(spiritSlider, spiritRatio <= criticalThresholdPercent);
        }
    }

    // Helper method to change the slider fill color
    void SetSliderColor(Slider slider, bool isCritical)
    {
        // Find the Fill image inside the slider
        Image fillImage = slider.fillRect?.GetComponent<Image>();
        if (fillImage != null)
        {
            if (isCritical)
            {
                fillImage.color = Color.red; // Turns red when critically low
            }
            else
            {
                fillImage.color = new Color(0.2f, 0.8f, 0.3f); // Default green color
            }
        }
    }
}