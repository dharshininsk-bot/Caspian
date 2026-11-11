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

    private void Awake()
    {
        // If attached directly to the button, grab reference automatically
        if (homeButton == null)
        {
            homeButton = GetComponent<Button>();
        }

        if (homeButton != null)
        {
            homeButton.onClick.AddListener(GoHomeDirectly);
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
            parentCanvas.sortingOrder = 999; 
        }
    }

    public void GoHomeDirectly()
    {
        Debug.Log("[ExistingHomeButtonHandler] Returning home directly. Target scene: " + targetSceneName);
        Time.timeScale = 1f;
        SceneManager.LoadScene(targetSceneName);
    }
}
