
using UnityEngine;
using UnityEngine.SceneManagement;

public class LocationInteraction : MonoBehaviour
{
    [Header("Interaction Button")]
    public GameObject interactionButton;

    [Header("Destination Scene")]
    public string sceneName;

    private void Start()
    {
        interactionButton.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            interactionButton.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            interactionButton.SetActive(false);
        }
    }

    public void LoadTargetScene()
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            string s = sceneName.ToLowerInvariant();
            if (s.Contains("job") || s.Contains("office"))
            {
                if (MoneyManager.Instance != null)
                {
                    MoneyManager.Instance.RecordJobClockIn();
                }
            }
        }

        SceneManager.LoadScene(sceneName);
    }
}
