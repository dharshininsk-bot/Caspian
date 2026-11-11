using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class GuaranteedHomeButton : MonoBehaviour, IPointerClickHandler
{
    [Header("Configuration")]
    [SerializeField] private string targetSceneName = "worldNew";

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
        canvas.sortingOrder = 9999; // Top priority above other UI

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
        
        // Directly navigate home on click (no confirmation modal)
        homeBtn.onClick.AddListener(GoHomeDirectly);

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

        Debug.Log("[HomeButton] Guaranteed Home UI Successfully Initialized!");
    }

    public void GoHomeDirectly()
    {
        Debug.Log("[HomeButton] Returning home directly. Target scene: " + targetSceneName);
        Time.timeScale = 1f;
        SceneManager.LoadScene(targetSceneName);
    }

    private void StretchToFit(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // Fallback interface to detect if raycasts are hitting this object at all
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("[HomeButton] OnPointerClick detected on object: " + eventData.pointerCurrentRaycast.gameObject?.name);
    }
}
