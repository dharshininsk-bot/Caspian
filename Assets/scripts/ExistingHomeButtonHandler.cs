using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ExistingHomeButtonHandler : MonoBehaviour
{
    [Header("Scene Configuration")]
    [SerializeField] private string targetSceneName = "worldNew";

    [Header("References")]
    [Tooltip("Assign your existing Home Button here. Leave empty if this script is attached directly to the button.")]
    [SerializeField] private Button homeButton;

    private GameObject confirmationPanel;

    private void Awake()
    {
        // If attached directly to the button, grab reference automatically
        if (homeButton == null)
        {
            homeButton = GetComponent<Button>();
        }

        if (homeButton != null)
        {
            homeButton.onClick.AddListener(ShowConfirmationDialog);
        }
        else
        {
            Debug.LogError("ExistingHomeButtonHandler: No Button component found!", this);
        }

        // Ensure the canvas hosting this is always active and visible
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            parentCanvas.gameObject.SetActive(true);
            // Optional: force high sorting order so it's always on top of other scene UI
            parentCanvas.sortingOrder = 999; 
        }

        BuildConfirmationUI();
    }

    private void BuildConfirmationUI()
    {
        // Find parent canvas to attach the dynamic popup overlay onto
        Transform canvasTransform = transform;
        if (transform.GetComponent<Canvas>() == null)
        {
            Canvas c = GetComponentInParent<Canvas>();
            if (c != null) canvasTransform = c.transform;
        }

        // Create Confirmation Panel (Simple, neutral monochrome design, hidden by default)
        confirmationPanel = new GameObject("DynamicConfirmationOverlay");
        confirmationPanel.transform.SetParent(canvasTransform, false);

        RectTransform panelRect = confirmationPanel.AddComponent<RectTransform>();
        StretchToFit(panelRect);

        Image panelBg = confirmationPanel.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.75f); // Semi-transparent black backdrop

        // Dialog Box Container
        GameObject dialogBox = new GameObject("DialogBox");
        dialogBox.transform.SetParent(confirmationPanel.transform, false);
        RectTransform dialogRect = dialogBox.AddComponent<RectTransform>();
        dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRect.pivot = new Vector2(0.5f, 0.5f);
        dialogRect.sizeDelta = new Vector2(400, 180);

        Image dialogImg = dialogBox.AddComponent<Image>();
        dialogImg.color = new Color(0.15f, 0.15f, 0.15f, 1f); // Dark monochrome box

        // Warning Text
        GameObject warningTextGO = new GameObject("WarningText");
        warningTextGO.transform.SetParent(dialogBox.transform, false);
        RectTransform warningRect = warningTextGO.AddComponent<RectTransform>();
        warningRect.anchorMin = new Vector2(0f, 0.4f);
        warningRect.anchorMax = new Vector2(1f, 1f);
        warningRect.offsetMin = new Vector2(10, 10);
        warningRect.offsetMax = new Vector2(-10, -10);

        Text warningText = warningTextGO.AddComponent<Text>();
        warningText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (warningText.font == null) warningText.font = Font.CreateDynamicFontFromOSFont("Arial", 18);
        
        warningText.text = "Your progress will be lost.\nAre you sure you want to exit?";
        warningText.alignment = TextAnchor.MiddleCenter;
        warningText.color = Color.white;
        warningText.fontSize = 18;

        // Button Container
        GameObject btnContainer = new GameObject("ButtonContainer");
        btnContainer.transform.SetParent(dialogBox.transform, false);
        RectTransform containerRect = btnContainer.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0f, 0f);
        containerRect.anchorMax = new Vector2(1f, 0.4f);
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        HorizontalLayoutGroup hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(20, 20, 10, 10);
        hlg.spacing = 20;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;

        // "Yes" Button
        CreateDialogButton("YesButton", btnContainer.transform, "Yes", ConfirmLeave);

        // "No" Button
        CreateDialogButton("NoButton", btnContainer.transform, "No", HideConfirmation);

        confirmationPanel.SetActive(false);
    }

    private void CreateDialogButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction action)
    {
        GameObject btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent, false);
        btnGO.AddComponent<RectTransform>();

        Image img = btnGO.AddComponent<Image>();
        img.color = new Color(0.3f, 0.3f, 0.3f, 1f);

        Button btn = btnGO.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        colors.highlightedColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        colors.pressedColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(action);

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(btnGO.transform, false);
        RectTransform txtRect = textGO.AddComponent<RectTransform>();
        StretchToFit(txtRect);

        Text txt = textGO.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (txt.font == null) txt.font = Font.CreateDynamicFontFromOSFont("Arial", 16);
        
        txt.text = label;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.fontSize = 16;
    }

    private void StretchToFit(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void ShowConfirmationDialog()
    {
        if (confirmationPanel != null)
            confirmationPanel.SetActive(true);
    }

    private void HideConfirmation()
    {
        if (confirmationPanel != null)
            confirmationPanel.SetActive(false);
    }

    private void ConfirmLeave()
    {
        SceneManager.LoadScene(targetSceneName);
    }
}