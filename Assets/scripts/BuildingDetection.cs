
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
        SceneManager.LoadScene(sceneName);
    }
}
