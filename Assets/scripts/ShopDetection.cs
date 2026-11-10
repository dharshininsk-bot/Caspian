
using UnityEngine;

public class ShopDetection : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Shop"))
        {
            Debug.Log("Enter Shop");
        }
    }
}
