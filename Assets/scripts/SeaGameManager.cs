using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

/// <summary>
/// Sea Beach Sand-Digging Game Manager.
/// Manages sand heap spawning within exact coordinates, 15-second ocean wave cycles,
/// item reveals (Pearls, Boots, Crabs), audio effects, score tracking, and game over condition (5 Crabs).
/// </summary>
public class SeaGameManager : MonoBehaviour
{
    [Header("Sprites (from Assets/Sea)")]
    public Sprite sandHeapSprite;
    public Sprite waterSprite;
    public Sprite pearlSprite;
    public Sprite bootsSprite;
    public Sprite crabSprite;
    public Sprite backgroundSandSprite;

    [Header("Audio Clips")]
    [Tooltip("Overall ambient/background sound (loops automatically)")]
    public AudioClip backgroundMusic;
    [Tooltip("Sound played whenever a sand heap is dug")]
    public AudioClip digSound;
    [Tooltip("Sound played when a Pearl is found")]
    public AudioClip pearlFoundSound;
    [Tooltip("Sound played when a Crab is found")]
    public AudioClip crabFoundSound;

    [Range(0f, 1f)] public float bgmVolume = 0.5f;
    [Range(0f, 1f)] public float sfxVolume = 1.0f;

    [Header("Bounding Box Coordinates (Z = 1.7)")]
    // Point 1: (-4.03,  0.61, 1.7) Top-Left
    // Point 2: (-4.03, -2.08, 1.7) Bottom-Left
    // Point 3: ( 6.33, -2.68, 1.7) Bottom-Right
    // Point 4: ( 6.33,  0.16, 1.7) Top-Right
    public Vector3 boundTopLeft     = new Vector3(-4.03f,  0.61f, 1.7f);
    public Vector3 boundBottomLeft  = new Vector3(-4.03f, -2.08f, 1.7f);
    public Vector3 boundBottomRight = new Vector3( 6.33f, -2.68f, 1.7f);
    public Vector3 boundTopRight    = new Vector3( 6.33f,  0.16f, 1.7f);

    [Header("Water Positions (Z = 2.1)")]
    public Vector3 waterInitialPos = new Vector3(0.14f,  3.39f, 2.1f);
    public Vector3 waterWashPos    = new Vector3(0.14f, -3.60f, 2.1f);

    [Header("Game Rules")]
    [Tooltip("Time between wave washes in seconds")]
    public float waveInterval = 15.0f;
    [Tooltip("Duration for water to surge down and recede back up")]
    public float waveSurgeDuration = 2.0f;
    [Tooltip("Maximum crabs before game over")]
    public int maxCrabs = 5;

    [Header("Scene Object References (Optional - auto created if null)")]
    public Transform waterObject;
    public Transform backgroundSandObject;

    // Public state
    public int pearlsCount = 0;
    public int crabsCount = 0;
    public bool IsGameOver => isGameOver;
    public bool IsWaveActive => isWaveActive;

    private bool isGameOver = false;
    private bool isWaveActive = false;
    private float waveTimer = 15.0f;

    private readonly List<SandHeap> activeHeaps = new List<SandHeap>();
    private string lastMessage = "";
    private float messageTimer = 0f;

    // Audio Sources
    private AudioSource bgmSource;
    private AudioSource sfxSource;

    void Awake()
    {
#if UNITY_EDITOR
        AutoAssignSpritesIfNull();
#endif
        SetupAudio();
    }

    void SetupAudio()
    {
        // Background / Overall Sound Source
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume;

        // Sound Effects Source
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;
    }

    void Start()
    {
        pearlsCount = 0;
        crabsCount = 0;
        isGameOver = false;
        isWaveActive = false;
        waveTimer = waveInterval;

        // Play overall background sound if assigned
        if (backgroundMusic != null && bgmSource != null)
        {
            bgmSource.clip = backgroundMusic;
            bgmSource.volume = bgmVolume;
            bgmSource.Play();
        }

        // Ensure background and water GameObjects exist
        SetupEnvironment();

        // Spawn first batch of 3-5 sand heaps
        SpawnHeaps();
    }

    void Update()
    {
        // Keep volumes synced if adjusted in Inspector during play
        if (bgmSource != null) bgmSource.volume = bgmVolume;
        if (sfxSource != null) sfxSource.volume = sfxVolume;

        if (isGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartGame();
            }
            return;
        }

        // Keep sand background covering full camera aspect
        FitBackgroundToCamera();

        // Raycast click detection as backup to OnMouseDown
        HandleMouseClick();

        // Message toast timer
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f) lastMessage = "";
        }

        // Wave countdown timer
        if (!isWaveActive)
        {
            waveTimer -= Time.deltaTime;

            if (waveTimer <= 0f)
            {
                StartCoroutine(TriggerWaveRoutine());
            }
        }
    }

    void HandleMouseClick()
    {
        if (Input.GetMouseButtonDown(0) && !isWaveActive)
        {
            if (Camera.main == null) return;
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 100f);

            foreach (var hit in hits)
            {
                SandHeap heap = hit.collider.GetComponentInParent<SandHeap>();
                if (heap != null && !heap.isDug)
                {
                    heap.Dig();
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Spawns 3 to 5 sand heaps at random positions strictly inside the bounding box.
    /// </summary>
    void SpawnHeaps()
    {
        int count = Random.Range(3, 6); // 3, 4, or 5 heaps
        float minSeparation = 1.4f;

        List<Vector3> chosenPositions = new List<Vector3>();

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = Vector3.zero;
            bool foundSpot = false;

            // Try up to 30 attempts to find a well-spaced position
            for (int attempt = 0; attempt < 30; attempt++)
            {
                pos = GetRandomPointInBoundingBox();

                bool tooClose = false;
                foreach (Vector3 p in chosenPositions)
                {
                    if (Vector2.Distance(new Vector2(pos.x, pos.y), new Vector2(p.x, p.y)) < minSeparation)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    foundSpot = true;
                    break;
                }
            }

            if (!foundSpot && chosenPositions.Count > 0)
            {
                // Fallback: take the random position anyway
                pos = GetRandomPointInBoundingBox();
            }

            chosenPositions.Add(pos);

            // Determine hidden item (e.g. 40% Pearl, 30% Boot, 30% Crab)
            SandHeap.ItemType item = ChooseRandomItem();
            CreateSandHeapObject(pos, item);
        }
    }

    SandHeap.ItemType ChooseRandomItem()
    {
        float roll = Random.value;
        if (roll < 0.40f) return SandHeap.ItemType.Pearl;
        if (roll < 0.70f) return SandHeap.ItemType.Boots;
        return SandHeap.ItemType.Crab;
    }

    void CreateSandHeapObject(Vector3 position, SandHeap.ItemType item)
    {
        GameObject heapObj = new GameObject("SandHeap_" + (activeHeaps.Count + 1));
        heapObj.transform.position = position;

        SandHeap heap = heapObj.AddComponent<SandHeap>();

        Sprite itemSprite = pearlSprite;
        if (item == SandHeap.ItemType.Boots) itemSprite = bootsSprite;
        else if (item == SandHeap.ItemType.Crab) itemSprite = crabSprite;

        heap.Initialize(this, item, sandHeapSprite, itemSprite);
        activeHeaps.Add(heap);
    }

    /// <summary>
    /// Returns a random point inside the 4-point bounding quad.
    /// </summary>
    Vector3 GetRandomPointInBoundingBox()
    {
        // Add small margin so heaps aren't right on the extreme border
        float u = Random.Range(0.06f, 0.94f);
        float v = Random.Range(0.08f, 0.92f);

        // Interpolate along X
        float x = Mathf.Lerp(boundTopLeft.x, boundTopRight.x, u);

        // Interpolate boundary Y at this X
        float yMin = Mathf.Lerp(boundBottomLeft.y, boundBottomRight.y, u);
        float yMax = Mathf.Lerp(boundTopLeft.y, boundTopRight.y, u);

        float y = Mathf.Lerp(yMin, yMax, v);
        float z = boundTopLeft.z; // 1.7f

        return new Vector3(x, y, z);
    }

    void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, sfxVolume);
        }
    }

    /// <summary>
    /// Called by a SandHeap when the player clicks it.
    /// </summary>
    public void OnHeapDug(SandHeap heap, SandHeap.ItemType item)
    {
        if (isGameOver) return;

        // Play digging sound effect
        PlaySFX(digSound);

        switch (item)
        {
            case SandHeap.ItemType.Pearl:
                pearlsCount++;
                PlaySFX(pearlFoundSound);
                ShowMessage("✨ Found a shiny Pearl! (+1 Point)", 2.5f);
                break;

            case SandHeap.ItemType.Boots:
                ShowMessage("👢 Just an old soggy boot...", 2.0f);
                break;

            case SandHeap.ItemType.Crab:
                crabsCount++;
                PlaySFX(crabFoundSound);
                ShowMessage($"🦀 OUCH! A Crab pinched you! ({crabsCount}/{maxCrabs})", 3.0f);

                if (crabsCount >= maxCrabs)
                {
                    TriggerGameOver();
                }
                break;
        }
    }

    /// <summary>
    /// Wave animation: Water surges from (0.14, 3.39, 2.1) down to (0.14, -3.6, 2.1),
    /// washes away the heaps, then recedes back up, and spawns 3-5 new heaps.
    /// </summary>
    IEnumerator TriggerWaveRoutine()
    {

        if (waterObject != null)
        {
            // 1. Water washes DOWN over the sand
            float elapsed = 0f;
            while (elapsed < waveSurgeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / waveSurgeDuration);
                waterObject.position = Vector3.Lerp(waterInitialPos, waterWashPos, t);
                yield return null;
            }

            waterObject.position = waterWashPos;

            // 2. Wave reached full surge: Wash away all existing heaps
            ClearAllHeaps();
            yield return new WaitForSeconds(0.4f);

            // 3. Water recedes BACK UP to initial position
            elapsed = 0f;
            while (elapsed < waveSurgeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / waveSurgeDuration);
                waterObject.position = Vector3.Lerp(waterWashPos, waterInitialPos, t);
                yield return null;
            }

            waterObject.position = waterInitialPos;
        }
        else
        {
            ClearAllHeaps();
            yield return new WaitForSeconds(1.0f);
        }

        // 4. Spawn 3 to 5 brand new heaps on fresh sand
        if (!isGameOver)
        {
            SpawnHeaps();
            waveTimer = waveInterval;
            isWaveActive = false;
        }
    }

    void ClearAllHeaps()
    {
        for (int i = activeHeaps.Count - 1; i >= 0; i--)
        {
            if (activeHeaps[i] != null)
            {
                activeHeaps[i].WashAway(0.4f);
            }
        }
        activeHeaps.Clear();
    }

    void TriggerGameOver()
    {
        isGameOver = true;

        // Award spirit from pearls collected (pearlsCount * 1 per pearl)
        if (MoneyManager.Instance != null && pearlsCount > 0)
        {
            MoneyManager.Instance.AddSpiritFromGame(pearlsCount);
        }
        ShowMessage("💀 5 Crabs pinched you! Game Over!", 10f);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void ShowMessage(string msg, float duration)
    {
        lastMessage = msg;
        messageTimer = duration;
    }

    /// <summary>
    /// Creates the background beach sand and water wave objects if they are not already set up in the scene.
    /// </summary>
    void SetupEnvironment()
    {
        // 1. Background Sand
        if (backgroundSandObject == null && backgroundSandSprite != null)
        {
            GameObject bg = new GameObject("Background_Sand");
            bg.transform.position = new Vector3(0f, 0f, 5.0f);

            SpriteRenderer sr = bg.AddComponent<SpriteRenderer>();
            sr.sprite = backgroundSandSprite;
            sr.sortingOrder = -10; // Furthest back

            backgroundSandObject = bg.transform;
        }

        FitBackgroundToCamera();

        // 2. Water Wave
        if (waterObject == null && waterSprite != null)
        {
            GameObject water = new GameObject("Ocean_Wave");
            water.transform.position = waterInitialPos;
            water.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            water.transform.localScale = new Vector3(1.35f, 1.2f, 1f);

            SpriteRenderer sr = water.AddComponent<SpriteRenderer>();
            sr.sprite = waterSprite;
            sr.sortingOrder = 15; // Renders OVER the sand and heaps when washing

            waterObject = water.transform;
        }
        else if (waterObject != null)
        {
            waterObject.position = waterInitialPos;
            waterObject.rotation = Quaternion.Euler(0f, 0f, 180f);
        }
    }

    /// <summary>
    /// Dynamically scales and centers the background sand image so it always covers
    /// 100% of the camera viewport across any screen aspect ratio (16:9, 16:10, 21:9, etc.).
    /// </summary>
    void FitBackgroundToCamera()
    {
        if (backgroundSandObject == null || backgroundSandSprite == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        float sandZ = backgroundSandObject.position.z;

        // 1. Center the background directly on the camera's X and Y
        backgroundSandObject.position = new Vector3(cam.transform.position.x, cam.transform.position.y, sandZ);

        // 2. Calculate camera frustum dimensions at the sand plane depth
        float distance = Mathf.Abs(sandZ - cam.transform.position.z);
        float frustumHeight;

        if (cam.orthographic)
        {
            frustumHeight = 2f * cam.orthographicSize;
        }
        else
        {
            frustumHeight = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        float frustumWidth = frustumHeight * cam.aspect;

        // 3. Measure native sprite dimensions
        Vector2 spriteSize = backgroundSandSprite.rect.size / backgroundSandSprite.pixelsPerUnit;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f) return;

        // 4. Calculate scale required to cover width and height with 10% safety margin
        float targetWidth = frustumWidth * 1.10f;
        float targetHeight = frustumHeight * 1.10f;

        float scaleX = targetWidth / spriteSize.x;
        float scaleY = targetHeight / spriteSize.y;

        // Aspect-fill: use the maximum scale so it completely fills the screen without black bars
        float fillScale = Mathf.Max(scaleX, scaleY);
        backgroundSandObject.localScale = new Vector3(fillScale, fillScale, 1f);
    }

#if UNITY_EDITOR
    [ContextMenu("Auto Assign Sea Sprites")]
    public void AutoAssignSpritesIfNull()
    {
        if (sandHeapSprite == null)
            sandHeapSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sea/sandHeap-removebg-preview.png");

        if (waterSprite == null)
            waterSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sea/—Pngtree—seawater_7081885.png");

        if (pearlSprite == null)
            pearlSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sea/pearl.png");

        if (bootsSprite == null)
            bootsSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sea/boots.png");

        if (crabSprite == null)
            crabSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sea/—Pngtree—crab clipart clip art style_5566610.png");

        if (backgroundSandSprite == null)
            backgroundSandSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sea/sand.jpg");
    }
#endif

    void OnGUI()
    {
        // Header HUD Style
        GUIStyle hudStyle = new GUIStyle(GUI.skin.box);
        hudStyle.fontSize = 20;
        hudStyle.fontStyle = FontStyle.Bold;
        hudStyle.normal.textColor = Color.white;
        hudStyle.alignment = TextAnchor.MiddleCenter;

        // Top-Right Stacked Layout Dimensions (lowered to clear the top status bar)
        float panelWidth = 240f;
        float panelHeight = 48f;
        float rightMargin = 20f;
        float spacing = 10f;
        float startX = Screen.width - panelWidth - rightMargin;
        float currentY = 65f; // Lowered from 20f so it sits cleanly below AU / SPIRIT

        // 1. Pearls Counter (Right, Row 1)
        GUI.backgroundColor = new Color(0.1f, 0.4f, 0.8f, 0.85f);
        GUI.Box(new Rect(startX, currentY, panelWidth, panelHeight), $"💎 Pearls: {pearlsCount}", hudStyle);
        currentY += panelHeight + spacing;

        // 2. Crabs Counter (Right, Row 2)
        Color crabColor = crabsCount >= 4 ? new Color(0.9f, 0.2f, 0.2f, 0.9f) : new Color(0.7f, 0.3f, 0.1f, 0.85f);
        GUI.backgroundColor = crabColor;
        GUI.Box(new Rect(startX, currentY, panelWidth, panelHeight), $"🦀 Crabs: {crabsCount} / {maxCrabs}", hudStyle);
        currentY += panelHeight + spacing;

        // 3. Wave Timer & Progress Bar (Right, Row 3)
        GUI.backgroundColor = new Color(0.1f, 0.6f, 0.7f, 0.85f);
        string waveText = isWaveActive ? "🌊 Wave Washing!" : $"🌊 Next Wave: {Mathf.CeilToInt(waveTimer)}s";
        GUI.Box(new Rect(startX, currentY, panelWidth, panelHeight), waveText, hudStyle);

        // Progress bar directly beneath the Wave Timer box
        if (!isWaveActive)
        {
            float progress = Mathf.Clamp01(1f - (waveTimer / waveInterval));
            GUI.backgroundColor = Color.cyan;
            GUI.Box(new Rect(startX, currentY + panelHeight + 3f, panelWidth * progress, 8f), GUIContent.none);
        }

        // 4. Toast Notification Message (Moved to Bottom-Center to clear top banners)
        if (!string.IsNullOrEmpty(lastMessage) && !isGameOver)
        {
            GUIStyle msgStyle = new GUIStyle(GUI.skin.box);
            msgStyle.fontSize = 22;
            msgStyle.fontStyle = FontStyle.Bold;
            msgStyle.alignment = TextAnchor.MiddleCenter;
            msgStyle.normal.textColor = Color.yellow;
            GUI.backgroundColor = new Color(0f, 0f, 0f, 0.75f);
            GUI.Box(new Rect((Screen.width - 450) / 2f, Screen.height - 65f, 450, 45), lastMessage, msgStyle);
        }

        // 5. Game Over Screen
        if (isGameOver)
        {
            GUI.backgroundColor = new Color(0f, 0f, 0f, 0.88f);
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 44;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.alignment = TextAnchor.MiddleCenter;
            titleStyle.normal.textColor = new Color(1f, 0.3f, 0.3f);

            GUIStyle infoStyle = new GUIStyle(GUI.skin.label);
            infoStyle.fontSize = 24;
            infoStyle.fontStyle = FontStyle.Bold;
            infoStyle.alignment = TextAnchor.MiddleCenter;
            infoStyle.normal.textColor = Color.white;

            float cx = Screen.width / 2f;
            float cy = Screen.height / 2f;

            GUI.Label(new Rect(cx - 250, cy - 130, 500, 60), "GAME OVER", titleStyle);
            GUI.Label(new Rect(cx - 250, cy - 65, 500, 40), $"You were pinched by {maxCrabs} crabs!", infoStyle);
            GUI.Label(new Rect(cx - 250, cy - 25, 500, 40), $"💎 Total Pearls Collected: {pearlsCount}", infoStyle);

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
            btnStyle.fontSize = 22;
            btnStyle.fontStyle = FontStyle.Bold;

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f, 1f);
            if (GUI.Button(new Rect(cx - 130, cy + 30, 260, 50), "Play Again (R)", btnStyle))
            {
                RestartGame();
            }

            GUI.backgroundColor = new Color(0.25f, 0.55f, 0.85f, 1f);
            if (GUI.Button(new Rect(cx - 130, cy + 90, 260, 50), "Go to Home", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("worldNew");
            }
        }
    }
}