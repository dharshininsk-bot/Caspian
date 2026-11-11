using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Helper component that binds a UI Text or TextMeshProUGUI element
/// to the central MoneyManager and updates automatically whenever the money changes.
/// </summary>
[DisallowMultipleComponent]
public class MoneyUI : MonoBehaviour
{
    [Header("Display Options")]
    [Tooltip("Text prepended to the number (e.g. 'AU ' or 'Money: AU ').")]
    public string prefix = "AU ";

    [Tooltip("Text appended after the number (e.g. ' credits').")]
    public string suffix = "";

    [Tooltip("Numeric format specifier (default 'N0' for thousands comma separator, e.g. 50,000).")]
    public string numberFormat = "N0";

    private TextMeshProUGUI tmpText;
    private Text legacyText;

    private void Awake()
    {
        tmpText = GetComponent<TextMeshProUGUI>();
        legacyText = GetComponent<Text>();
    }

    private void OnEnable()
    {
        MoneyManager.OnMoneyChanged += UpdateDisplay;
        if (MoneyManager.Instance != null)
        {
            UpdateDisplay(MoneyManager.Instance.CurrentMoney);
        }
    }

    private void OnDisable()
    {
        MoneyManager.OnMoneyChanged -= UpdateDisplay;
    }

    private void Start()
    {
        if (MoneyManager.Instance != null)
        {
            UpdateDisplay(MoneyManager.Instance.CurrentMoney);
        }
    }

    public void UpdateDisplay(float amount)
    {
        string formatted = $"{prefix}{amount.ToString(numberFormat)}{suffix}";

        if (tmpText != null)
        {
            tmpText.text = formatted;
        }
        else if (legacyText != null)
        {
            legacyText.text = formatted;
        }
    }
}

