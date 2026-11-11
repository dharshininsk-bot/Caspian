using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class GuaranteedHomeButton : MonoBehaviour, IPointerClickHandler
{
    [Header("Configuration")]
    [SerializeField] private string targetSceneName = "worldNew";

    private GameObject confirmationPanel;

    private void Awake()
    {
        Debug.Log("[HomeButton] Awake called in scene: " + SceneManager.GetActiveScene().name);
        CreateHomeUI();
    }

    private void CreateHomeUI()
    {
        // 1. Create a dedicated Overlay Canvas that renders strictly on top of everything
        GameObject canvasGO = new GameObject("_GuaranteedHomeCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999; // Top priority above all other UI and OnGUI elements

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Ensure an EventSystem exists in the scene so UI clicks are registered!
        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject eventSystemGO = new GameObject("_AutoEventSystem");
            eventSystemGO.AddComponent<EventSystem>();
            eventSystemGO.AddComponent<StandaloneInputModule>();
            Debug.Log("[HomeButton] No EventSystem found in scene. Automatically created one!");
        }

        canvasGO.AddComponent<GraphicRaycaster>();

        // 2. Create the Home Button (Anchored to Bottom-Left)
        GameObject homeBtnGO = new GameObject("HomeButton");
        homeBtnGO.transform.SetParent(canvasGO.transform, false);

        RectTransform btnRect = homeBtnGO.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0, 0);
        btnRect.anchorMax = new Vector2(0, 0);
        btnRect.pivot = new Vector2(0, 0);
        btnRect.anchoredPosition = new Vector2(25, 25);
        btnRect.sizeDelta = new Vector2(110, 45);

        Image btnImg = homeBtnGO.AddComponent<Image>();
        btnImg.color = new Color(0.15f, 0.15f, 0.15f, 0.95f); // Dark monochrome gray

        Button homeBtn = homeBtnGO.AddComponent<Button>();
        ColorBlock colors = homeBtn.colors;
        colors.normalColor = new Color(0.15f, 0.15f, 0.15f, 0.95f);
        colors.highlightedColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        colors.pressedColor = new Color(0.05f, 0.05f, 0.05f, 1f);
        homeBtn.colors = colors;
        
        // Hook up listener and debug log verification
        homeBtn.onClick.AddListener(() => {
            Debug.Log("[HomeButton] Home Button was successfully clicked!");
            ShowConfirmation();
        });

        // Home Button Text
        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(homeBtnGO.transform, false);
        RectTransform txtRect = textGO.AddComponent<RectTransform>();
        StretchToFit(txtRect);

        Text txt = textGO.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (txt.font == null) txt.font = Font.CreateDynamicFontFromOSFont("Arial", 16);
        txt.text = "HOME";
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.fontSize = 16;
        txt.fontStyle = FontStyle.Bold;

        // 3. Create the Confirmation Dialog Panel (Hidden by default)
        confirmationPanel = new GameObject("ConfirmationOverlay");
        confirmationPanel.transform.SetParent(canvasGO.transform, false);
        RectTransform panelRect = confirmationPanel.AddComponent<RectTransform>();
        StretchToFit(panelRect);

        Image panelBg = confirmationPanel.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.8f); // Semi-transparent black backdrop

        // Dialog Box Container
        GameObject dialogBox = new GameObject("DialogBox");
        dialogBox.transform.SetParent(confirmationPanel.transform, false);
        RectTransform dialogRect = dialogBox.AddComponent<RectTransform>();
        dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRect.pivot = new Vector2(0.5f, 0.5f);
        dialogRect.sizeDelta = new Vector2(420, 190);

        Image dialogImg = dialogBox.AddComponent<Image>();
        dialogImg.color = new Color(0.12f, 0.12f, 0.12f, 1f);

        // Warning Text
        GameObject warningTextGO = new GameObject("WarningText");
        warningTextGO.transform.SetParent(dialogBox.transform, false);
        RectTransform warningRect = warningTextGO.AddComponent<RectTransform>();
        warningRect.anchorMin = new Vector2(0f, 0.4f);
        warningRect.anchorMax = new Vector2(1f, 1f);
        warningRect.offsetMin = new Vector2(15, 10);
        warningRect.offsetMax = new Vector2(-15, -10);

        Text warningText = warningTextGO.AddComponent<Text>();
        warningText.font = txt.font;
        warningText.text = "Your progress will be lost.\nAre you sure you want to exit?";
        warningText.alignment = TextAnchor.MiddleCenter;
        warningText.color = Color.white;
        warningText.fontSize = 18;

        // Button Container (Yes / No)
        GameObject btnContainer = new GameObject("ButtonContainer");
        btnContainer.transform.SetParent(dialogBox.transform, false);
        RectTransform containerRect = btnContainer.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0f, 0f);
        containerRect.anchorMax = new Vector2(1f, 0.4f);
        containerRect.offsetMin = new Vector2(20, 15);
        containerRect.offsetMax = new Vector2(-20, -10);

        HorizontalLayoutGroup hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 25;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        // "Yes" Button
        CreateDialogButton("YesButton", btnContainer.transform, "Yes", () => {
            Debug.Log("[HomeButton] Confirmation 'YES' clicked. Loading scene: " + targetSceneName);
            ConfirmLeave();
        });

        // "No" Button
        CreateDialogButton("NoButton", btnContainer.transform, "No", () => {
            Debug.Log("[HomeButton] Confirmation 'NO' clicked. Closing dialog.");
            HideConfirmation();
        });

        confirmationPanel.SetActive(false);
        Debug.Log("[HomeButton] UI Successfully Generated & Initialized!");
    }

    private void CreateDialogButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction action)
    {
        GameObject btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent, false);

        Image img = btnGO.AddComponent<Image>();
        img.color = new Color(0.25f, 0.25f, 0.25f, 1f);

        Button btn = btnGO.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.25f, 0.25f, 0.25f, 1f);
        colors.highlightedColor = new Color(0.4f, 0.4f, 0.4f, 1f);
        colors.pressedColor = new Color(0.1f, 0.1f, 0.1f, 1f);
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
        txt.fontStyle = FontStyle.Bold;
    }

    private void StretchToFit(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void ShowConfirmation()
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

    // Fallback interface to detect if raycasts are hitting this object at all
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("[HomeButton] OnPointerClick detected on object: " + eventData.pointerCurrentRaycast.gameObject?.name);
    }
}