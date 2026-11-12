using UnityEngine;
using TMPro;

public class ShopUI : MonoBehaviour
{
    [Header("Price Text Displays (Assign your 3 TextMeshPro components)")]
    [SerializeField] private TextMeshProUGUI[] priceTexts;

    private void OnEnable()
    {
        // Listen to decade changes so prices update automatically when a decade passes
        MoneyManager.OnDecadeChanged += HandleDecadeChanged;
        RefreshPrices();
    }

    private void OnDisable()
    {
        MoneyManager.OnDecadeChanged -= HandleDecadeChanged;
    }

    private void Start()
    {
        RefreshPrices();
    }

    /// <summary>
    /// Fetches the current cycle price from MoneyManager and updates all 3 TextMeshPro fields.
    /// </summary>
    public void RefreshPrices()
    {
        if (MoneyManager.Instance == null || priceTexts == null) return;

        // Gets the current game cost for this decade from MoneyManager (e.g., 200, 250, 320, 400)
        float currentCyclePrice = MoneyManager.Instance.GetCurrentGameCost();
        string formattedPrice = MoneyManager.Instance.FormatMoney(currentCyclePrice);

        // Update all assigned TextMeshPro components with the same price
        for (int i = 0; i < priceTexts.Length; i++)
        {
            if (priceTexts[i] != null)
            {
                priceTexts[i].text = formattedPrice;
            }
        }
    }

    private void HandleDecadeChanged(int newDecadeIndex)
    {
        RefreshPrices();
    }
}