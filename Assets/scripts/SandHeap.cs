using UnityEngine;
using System.Collections;

/// <summary>
/// Represents a single clickable sand heap on the beach.
/// Can be dug up by the player to reveal a Pearl, Boots, or a Crab.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class SandHeap : MonoBehaviour
{
    public enum ItemType
    {
        Pearl,
        Boots,
        Crab
    }

    [Header("State")]
    public ItemType hiddenItem;
    public bool isDug = false;

    private SeaGameManager manager;
    private SpriteRenderer heapRenderer;
    private GameObject itemObj;
    private SpriteRenderer itemRenderer;
    private BoxCollider boxCol;

    /// <summary>
    /// Initializes the sand heap with its hidden item and visuals.
    /// </summary>
    public void Initialize(SeaGameManager gameManager, ItemType item, Sprite heapSprite, Sprite itemSprite)
    {
        this.manager = gameManager;
        this.hiddenItem = item;
        this.isDug = false;

        // 1. Setup Sand Heap Sprite
        heapRenderer = GetComponent<SpriteRenderer>();
        if (heapRenderer == null) heapRenderer = gameObject.AddComponent<SpriteRenderer>();
        heapRenderer.sprite = heapSprite;
        heapRenderer.sortingOrder = 5;

        // Scale heap to natural size (~1.6 units wide)
        transform.localScale = new Vector3(0.32f, 0.32f, 1f);

        // 2. Setup Click Collider
        boxCol = GetComponent<BoxCollider>();
        if (boxCol == null) boxCol = gameObject.AddComponent<BoxCollider>();
        boxCol.size = new Vector3(5.0f, 3.2f, 1.0f); // Generous click target
        boxCol.center = Vector3.zero;

        // 3. Setup Hidden Item child GameObject
        itemObj = new GameObject("HiddenItem_" + item);
        itemObj.transform.SetParent(transform);
        itemObj.transform.localPosition = new Vector3(0f, 0.15f, -0.1f);

        itemRenderer = itemObj.AddComponent<SpriteRenderer>();
        itemRenderer.sprite = itemSprite;
        itemRenderer.sortingOrder = 8; // Renders above sand heap

        // Scale item appropriately based on item type
        switch (item)
        {
            case ItemType.Pearl:
                itemObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                break;
            case ItemType.Boots:
                itemObj.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
                break;
            case ItemType.Crab:
                itemObj.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
                break;
        }

        // Initially hidden
        itemObj.SetActive(false);
    }

    void OnMouseDown()
    {
        Dig();
    }

    /// <summary>
    /// Player digs the sand heap.
    /// </summary>
    public void Dig()
    {
        if (isDug) return;
        if (manager != null && (manager.IsGameOver || manager.IsWaveActive)) return;

        isDug = true;

        // Reveal the hidden item with animation
        if (itemObj != null)
        {
            itemObj.SetActive(true);
            StartCoroutine(ItemRevealAnimation());
        }

        // Visual change to sand heap: flatten/sink it
        StartCoroutine(HeapSinkAnimation());

        // Notify game manager
        if (manager != null)
        {
            manager.OnHeapDug(this, hiddenItem);
        }
    }

    IEnumerator ItemRevealAnimation()
    {
        Vector3 baseScale = itemObj.transform.localScale;
        Vector3 startPos = itemObj.transform.localPosition;
        Vector3 peakPos = startPos + new Vector3(0f, 0.4f, 0f);

        float duration = 0.35f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // Pop & bounce easing
            float scalePop = Mathf.Sin(t * Mathf.PI) * 0.35f;
            itemObj.transform.localScale = baseScale * (1f + scalePop);
            itemObj.transform.localPosition = Vector3.Lerp(startPos, peakPos, Mathf.SmoothStep(0f, 1f, t));

            yield return null;
        }

        // Small wiggle for crab
        if (hiddenItem == ItemType.Crab)
        {
            for (int i = 0; i < 4; i++)
            {
                itemObj.transform.localRotation = Quaternion.Euler(0, 0, 10f);
                yield return new WaitForSeconds(0.06f);
                itemObj.transform.localRotation = Quaternion.Euler(0, 0, -10f);
                yield return new WaitForSeconds(0.06f);
            }
            itemObj.transform.localRotation = Quaternion.identity;
        }
    }

    IEnumerator HeapSinkAnimation()
    {
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = new Vector3(startScale.x * 0.85f, startScale.y * 0.45f, startScale.z);
        Color startColor = heapRenderer.color;
        Color dugColor = new Color(0.78f, 0.72f, 0.65f, 0.75f); // Darker moist dug sand

        float duration = 0.25f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            heapRenderer.color = Color.Lerp(startColor, dugColor, t);

            yield return null;
        }
    }

    /// <summary>
    /// Smoothly dissolves/washes away when the wave rolls over it.
    /// </summary>
    public void WashAway(float duration = 0.5f)
    {
        StartCoroutine(WashAwayRoutine(duration));
    }

    IEnumerator WashAwayRoutine(float duration)
    {
        if (boxCol != null) boxCol.enabled = false;

        Vector3 startScale = transform.localScale;
        Color heapStartColor = heapRenderer != null ? heapRenderer.color : Color.white;
        Color itemStartColor = itemRenderer != null ? itemRenderer.color : Color.white;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);

            if (heapRenderer != null)
            {
                Color c = heapStartColor;
                c.a = Mathf.Lerp(heapStartColor.a, 0f, t);
                heapRenderer.color = c;
            }

            if (itemRenderer != null)
            {
                Color c = itemStartColor;
                c.a = Mathf.Lerp(itemStartColor.a, 0f, t);
                itemRenderer.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}

