using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneHomeManager : MonoBehaviour
{
    [Header("Scene Configuration")]
    [SerializeField] private string targetSceneName = "WorldNew";

    private Canvas overlayCanvas;
    private GameObject confirmationPanel;

    private void Awake()
    {
        CreateUI();
    }

    private void CreateUI()
    {
        // 1. Create top-level Overlay Canvas (Ensures visibility over existing scene UI)
        GameObject canvasGO = new GameObject("HomeUI_Canvas");
        canvasGO.transform.SetParent(transform);
        
        overlayCanvas = canvasGO.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 999; // Top priority rendering

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGO.AddComponent<GraphicRaycaster>();

        // 2. Create Persistent Home Button (Top-Right Anchor)
        GameObject homeBtnGO = CreateUIElement("HomeButton", canvasGO.transform);
        RectTransform btnRect = homeBtnGO.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(1, 1);
        btnRect.anchorMax = new Vector2(1, 1);
        btnRect.pivot = new Vector2(1, 1);
        btnRect.anchoredPosition = new Vector2(-20, -20);
        btnRect.sizeDelta = new Vector2(100, 40);

        Image btnImg = homeBtnGO.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.2f, 0.2f, 0.9f); // Dark Gray

        Button homeBtn = homeBtnGO.AddComponent<Button>();
        ColorBlock colors = homeBtn.colors;
        colors.normalColor = new Color(0.2f, 0.2f, 0.2f, 0.9f);
        colors.highlightedColor = new Color(0.35f, 0.35f, 0.35f, 1f);
        colors.pressedColor = new Color(0.1f, 0.1f, 0.1f, 1f);
        homeBtn.colors = colors;
        homeBtn.onClick.AddListener(ShowConfirmation);

        // Home Button Text
        GameObject btnTextGO = CreateUIElement("Text", homeBtnGO.transform);
        Text btnText = btnTextGO.AddComponent<Text>();
        btnText.font = Font.CreateDynamicFontFromOSFont("Arial", 16);
        btnText.text = "HOME";
        btnText.alignment = TextAnchor.MiddleCenter;
        btnText.color = Color.white;
        StretchToFit(btnTextGO.GetComponent<RectTransform>());

        // 3. Create Confirmation Panel Overlay (Hidden by default)
        confirmationPanel = CreateUIElement("ConfirmationPanel", canvasGO.transform);
        RectTransform panelRect = confirmationPanel.GetComponent<RectTransform>();
        StretchToFit(panelRect);

        Image panelBg = confirmationPanel.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.75f); // Semi-transparent black background backdrop

        // Dialog Box Container
        GameObject dialogBox = CreateUIElement("DialogBox", confirmationPanel.transform);
        RectTransform dialogRect = dialogBox.GetComponent<RectTransform>();
        dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRect.pivot = new Vector2(0.5f, 0.5f);
        dialogRect.sizeDelta = new Vector2(400, 180);

        Image dialogImg = dialogBox.AddComponent<Image>();
        dialogImg.color = new Color(0.15f, 0.15f, 0.15f, 1f); // Dark Container

        // Warning Text
        GameObject warningTextGO = CreateUIElement("WarningText", dialogBox.transform);
        RectTransform warningRect = warningTextGO.GetComponent<RectTransform>();
        warningRect.anchorMin = new Vector2(0f, 0.4f);
        warningRect.anchorMax = new Vector2(1f, 1f);
        warningRect.offsetMin = new Vector2(10, 10);
        warningRect.offsetMax = new Vector2(-10, -10);

        Text warningText = warningTextGO.AddComponent<Text>();
        warningText.font = Font.CreateDynamicFontFromOSFont("Arial", 18);
        warningText.text = "Your progress will be lost.\nAre you sure you want to exit?";
        warningText.alignment = TextAnchor.MiddleCenter;
        warningText.color = Color.white;

        // Button Container (Yes / No)
        GameObject btnContainer = CreateUIElement("ButtonContainer", dialogBox.transform);
        RectTransform containerRect = btnContainer.GetComponent<RectTransform>();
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

    private GameObject CreateUIElement(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    private void CreateDialogButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction action)
    {
        GameObject btnGO = CreateUIElement(name, parent);
        Image img = btnGO.AddComponent<Image>();
        img.color = new Color(0.3f, 0.3f, 0.3f, 1f);

        Button btn = btnGO.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.3f, 0.3f, 0.3f, 1f);
        colors.highlightedColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        colors.pressedColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(action);

        GameObject textGO = CreateUIElement("Text", btnGO.transform);
        Text txt = textGO.AddComponent<Text>();
        txt.font = Font.CreateDynamicFontFromOSFont("Arial", 16);
        txt.text = label;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        StretchToFit(textGO.GetComponent<RectTransform>());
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
        confirmationPanel.SetActive(true);
    }

    private void HideConfirmation()
    {
        confirmationPanel.SetActive(false);
    }

    private void ConfirmLeave()
    {
        SceneManager.LoadScene(targetSceneName);
    }
}