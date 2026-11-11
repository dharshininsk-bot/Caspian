using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Helper component that binds a UI Text or TextMeshProUGUI element
/// to the central MoneyManager Spirit stat and updates automatically whenever Spirit changes.
/// </summary>
[DisallowMultipleComponent]
public class SpiritUI : MonoBehaviour
{
    [Header("Display Options")]
    [Tooltip("Text prepended to the number (e.g. 'Spirit: ' or 'Mental Health: ').")]
    public string prefix = "Spirit: ";

    [Tooltip("Text appended after the number (e.g. '%').")]
    public string suffix = "%";

    [Tooltip("Format string for numeric value (e.g. 'F0').")]
    public string numberFormat = "F0";

    [Header("Color Coding")]
    public bool enableColorCoding = true;
    public Color highSpiritColor = new Color(0.4f, 0.95f, 0.6f);   // > 50%
    public Color mediumSpiritColor = new Color(1f, 0.85f, 0.3f);    // 20% - 50%
    public Color criticalSpiritColor = new Color(1f, 0.2f, 0.2f);   // < 20%

    private TextMeshProUGUI tmpText;
    private Text legacyText;

    private void Awake()
    {
        tmpText = GetComponent<TextMeshProUGUI>();
        legacyText = GetComponent<Text>();
    }

    private void OnEnable()
    {
        MoneyManager.OnSpiritChanged += UpdateDisplay;
        if (MoneyManager.Instance != null)
        {
            UpdateDisplay(MoneyManager.Instance.CurrentSpirit);
        }
    }

    private void OnDisable()
    {
        MoneyManager.OnSpiritChanged -= UpdateDisplay;
    }

    private void Start()
    {
        if (MoneyManager.Instance != null)
        {
            UpdateDisplay(MoneyManager.Instance.CurrentSpirit);
        }
    }

    public void UpdateDisplay(float spiritValue)
    {
        string formatted = $"{prefix}{spiritValue.ToString(numberFormat)}{suffix}";

        Color targetColor = Color.white;
        if (enableColorCoding)
        {
            if (spiritValue < 20f) targetColor = criticalSpiritColor;
            else if (spiritValue < 50f) targetColor = mediumSpiritColor;
            else targetColor = highSpiritColor;
        }

        if (tmpText != null)
        {
            tmpText.text = formatted;
            if (enableColorCoding) tmpText.color = targetColor;
        }
        else if (legacyText != null)
        {
            legacyText.text = formatted;
            if (enableColorCoding) legacyText.color = targetColor;
        }
    }
}

