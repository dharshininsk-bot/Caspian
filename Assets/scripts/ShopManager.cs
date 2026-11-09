using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [Header("Currency & Stats")]
    public int playerMoney = 1000;             // Starting money
    public int itemCost = 100;                 // Cost per item
    public int playerSpirit = 0;               // Spirit stat
    public int spiritIncreaseAmount = 10;      // How much spirit increases per purchase

    [Header("Max Stats (for Sliders)")]
    public float maxMoney = 1000f;             // Maximum money for slider scaling
    public float maxSpirit = 100f;             // Maximum spirit for slider scaling
    public float criticalThresholdPercent = 0.2f; // 20% or lower turns red

    [Header("UI References (Text)")]
    public TextMeshProUGUI moneyText;          // Top-left shop money display
    public TextMeshProUGUI statsMoneyText;     // Money text inside the stats canvas
    public TextMeshProUGUI statsSpiritText;    // Spirit text inside the stats canvas

    [Header("UI References (Sliders)")]
    public Slider moneySlider;                 // Money slider on stats canvas
    public Slider spiritSlider;                // Spirit slider on stats canvas

    [Header("Canvas References")]
    public GameObject buyAssetsCanvas;         // "Buy-assets" canvas
    public GameObject buyedCanvas;             // "Buyed" canvas (item bought / insufficient funds)
    public GameObject statsCanvas;             // "Buyed (1)" canvas (Money and Spirit stats)

    [Header("Buyed Canvas UI")]
    public Image displayedItemImage;           // The UI Image component in Buyed canvas

    void Start()
    {
        UpdateUI();
        
        // Initial canvas setup
        if (buyAssetsCanvas != null) buyAssetsCanvas.SetActive(true);
        if (buyedCanvas != null) buyedCanvas.SetActive(false);
        if (statsCanvas != null) statsCanvas.SetActive(false);
    }

    // Called when clicking an item button in the shop
    public void BuyItem(string itemName)
    {
        if (playerMoney >= itemCost)
        {
            // Sufficient funds
            playerMoney -= itemCost;
            playerSpirit += spiritIncreaseAmount; // Increase spirit stat
            UpdateUI();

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

    void UpdateUI()
    {
        // Top-left shop money text
        if (moneyText != null)
        {
            moneyText.text = "Money: $" + playerMoney;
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
            moneySlider.maxValue = maxMoney;
            moneySlider.value = playerMoney;
            float moneyRatio = (float)playerMoney / maxMoney;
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
                fillImage.color = new Color(0.2f, 0.8f, 0.3f); // Default green color (adjust as you like)
            }
        }
    }
}