
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class SeaGameManager : MonoBehaviour
{
    [Header("Sprites")]
    public Sprite sandHeapSprite;
    public Sprite waterSprite;
    public Sprite pearlSprite;
    public Sprite bootsSprite;
    public Sprite crabSprite;
    public Sprite backgroundSandSprite;

    [Header("Audio Clips")]
    public AudioClip backgroundMusic;
    public AudioClip digSound;
    public AudioClip pearlFoundSound;
    public AudioClip crabFoundSound;

    [Range(0f, 1f)] public float bgmVolume = 0.5f;
    [Range(0f, 1f)] public float sfxVolume = 1.0f;

    [Header("Bounding Box Coordinates")]
    public Vector3 boundTopLeft = new Vector3(-4.03f, 0.61f, 1.7f);
    public Vector3 boundBottomLeft = new Vector3(-4.03f, -2.08f, 1.7f);
    public Vector3 boundBottomRight = new Vector3(6.33f, -2.68f, 1.7f);
    public Vector3 boundTopRight = new Vector3(6.33f, 0.16f, 1.7f);

    [Header("Water Positions")]
    public Vector3 waterInitialPos = new Vector3(0.14f, 3.39f, 2.1f);
    public Vector3 waterWashPos = new Vector3(0.14f, -3.60f, 2.1f);

    [Header("Game Rules")]
    public float waveInterval = 15.0f;
    public float waveSurgeDuration = 2.0f;
    public int maxCrabs = 5;

    [Header("Scene Object References")]
    public Transform waterObject;
    public Transform backgroundSandObject;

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
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume;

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

        if (backgroundMusic != null && bgmSource != null)
        {
            bgmSource.clip = backgroundMusic;
            bgmSource.volume = bgmVolume;
            bgmSource.Play();
        }

        SetupEnvironment();
        SpawnHeaps();
    }

    void Update()
    {
        if (bgmSource != null)
            bgmSource.volume = bgmVolume;

        if (sfxSource != null)
            sfxSource.volume = sfxVolume;

        if (isGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartGame();
            }

            return;
        }

        FitBackgroundToCamera();

        HandleMouseClick();

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;

            if (messageTimer <= 0f)
                lastMessage = "";
        }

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
            if (Camera.main == null)
                return;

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

    void SpawnHeaps()
    {
        int count = Random.Range(3, 6);
        float minSeparation = 1.4f;

        List<Vector3> chosenPositions = new List<Vector3>();

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = Vector3.zero;
            bool foundSpot = false;

            for (int attempt = 0; attempt < 30; attempt++)
            {
                pos = GetRandomPointInBoundingBox();

                bool tooClose = false;

                foreach (Vector3 p in chosenPositions)
                {
                    if (Vector2.Distance(
                        new Vector2(pos.x, pos.y),
                        new Vector2(p.x, p.y)) < minSeparation)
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
                pos = GetRandomPointInBoundingBox();
            }

            chosenPositions.Add(pos);

            SandHeap.ItemType item = ChooseRandomItem();

            CreateSandHeapObject(pos, item);
        }
    }

    SandHeap.ItemType ChooseRandomItem()
    {
        float roll = Random.value;

        if (roll < 0.40f)
            return SandHeap.ItemType.Pearl;

        if (roll < 0.70f)
            return SandHeap.ItemType.Boots;

        return SandHeap.ItemType.Crab;
    }

    void CreateSandHeapObject(Vector3 position, SandHeap.ItemType item)
    {
        GameObject heapObj = new GameObject("SandHeap_" + (activeHeaps.Count + 1));

        heapObj.transform.position = position;

        SandHeap heap = heapObj.AddComponent<SandHeap>();

        Sprite itemSprite = pearlSprite;

        if (item == SandHeap.ItemType.Boots)
            itemSprite = bootsSprite;
        else if (item == SandHeap.ItemType.Crab)
            itemSprite = crabSprite;

        heap.Initialize(this, item, sandHeapSprite, itemSprite);

        activeHeaps.Add(heap);
    }

    Vector3 GetRandomPointInBoundingBox()
    {
        float u = Random.Range(0.06f, 0.94f);
        float v = Random.Range(0.08f, 0.92f);

        float x = Mathf.Lerp(boundTopLeft.x, boundTopRight.x, u);

        float yMin = Mathf.Lerp(boundBottomLeft.y, boundBottomRight.y, u);
        float yMax = Mathf.Lerp(boundTopLeft.y, boundTopRight.y, u);

        float y = Mathf.Lerp(yMin, yMax, v);

        float z = boundTopLeft.z;

        return new Vector3(x, y, z);
    }

    void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, sfxVolume);
        }
    }

    public void OnHeapDug(SandHeap heap, SandHeap.ItemType item)
    {
        if (isGameOver)
            return;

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

                ShowMessage(
                    $"🦀 OUCH! A Crab pinched you! ({crabsCount}/{maxCrabs})",
                    3.0f
                );

                if (crabsCount >= maxCrabs)
                {
                    TriggerGameOver();
                }

                break;
        }
    }

    IEnumerator TriggerWaveRoutine()
    {
        // IMPORTANT FIX: Prevent multiple wave coroutines.
        if (isWaveActive || isGameOver)
            yield break;

        isWaveActive = true;

        if (waterObject != null)
        {
            // Water moves DOWN
            float elapsed = 0f;

            while (elapsed < waveSurgeDuration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.SmoothStep(
                    0f,
                    1f,
                    elapsed / waveSurgeDuration
                );

                waterObject.position = Vector3.Lerp(
                    waterInitialPos,
                    waterWashPos,
                    t
                );

                yield return null;
            }

            waterObject.position = waterWashPos;

            // Remove all existing heaps
            ClearAllHeaps();

            yield return new WaitForSeconds(0.4f);

            // Water moves UP
            elapsed = 0f;

            while (elapsed < waveSurgeDuration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.SmoothStep(
                    0f,
                    1f,
                    elapsed / waveSurgeDuration
                );

                waterObject.position = Vector3.Lerp(
                    waterWashPos,
                    waterInitialPos,
                    t
                );

                yield return null;
            }

            waterObject.position = waterInitialPos;
        }
        else
        {
            ClearAllHeaps();

            yield return new WaitForSeconds(1.0f);
        }

        // Spawn fresh heaps after the wave
        if (!isGameOver)
        {
            SpawnHeaps();

            waveTimer = waveInterval;
        }

        // Allow the next wave to start
        isWaveActive = false;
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

        if (MoneyManager.Instance != null && pearlsCount > 0)
        {
            MoneyManager.Instance.AddSpiritFromGame(pearlsCount);
        }

        ShowMessage("💀 5 Crabs pinched you! Game Over!", 10f);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    void ShowMessage(string msg, float duration)
    {
        lastMessage = msg;
        messageTimer = duration;
    }

    void SetupEnvironment()
    {
        if (backgroundSandObject == null && backgroundSandSprite != null)
        {
            GameObject bg = new GameObject("Background_Sand");

            bg.transform.position = new Vector3(0f, 0f, 5.0f);

            SpriteRenderer sr = bg.AddComponent<SpriteRenderer>();

            sr.sprite = backgroundSandSprite;
            sr.sortingOrder = -10;

            backgroundSandObject = bg.transform;
        }

        FitBackgroundToCamera();

        if (waterObject == null && waterSprite != null)
        {
            GameObject water = new GameObject("Ocean_Wave");

            water.transform.position = waterInitialPos;

            water.transform.rotation = Quaternion.Euler(0f, 0f, 180f);

            water.transform.localScale = new Vector3(1.35f, 1.2f, 1f);

            SpriteRenderer sr = water.AddComponent<SpriteRenderer>();

            sr.sprite = waterSprite;
            sr.sortingOrder = 15;

            waterObject = water.transform;
        }
        else if (waterObject != null)
        {
            waterObject.position = waterInitialPos;

            waterObject.rotation = Quaternion.Euler(0f, 0f, 180f);
        }
    }

    void FitBackgroundToCamera()
    {
        if (backgroundSandObject == null || backgroundSandSprite == null)
            return;

        Camera cam = Camera.main;

        if (cam == null)
            return;

        float sandZ = backgroundSandObject.position.z;

        backgroundSandObject.position = new Vector3(
            cam.transform.position.x,
            cam.transform.position.y,
            sandZ
        );

        float distance = Mathf.Abs(
            sandZ - cam.transform.position.z
        );

        float frustumHeight;

        if (cam.orthographic)
        {
            frustumHeight = 2f * cam.orthographicSize;
        }
        else
        {
            frustumHeight = 2f * distance *
                Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        float frustumWidth = frustumHeight * cam.aspect;

        Vector2 spriteSize =
            backgroundSandSprite.rect.size /
            backgroundSandSprite.pixelsPerUnit;

        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
            return;

        float targetWidth = frustumWidth * 1.10f;
        float targetHeight = frustumHeight * 1.10f;

        float scaleX = targetWidth / spriteSize.x;
        float scaleY = targetHeight / spriteSize.y;

        float fillScale = Mathf.Max(scaleX, scaleY);

        backgroundSandObject.localScale = new Vector3(
            fillScale,
            fillScale,
            1f
        );
    }

#if UNITY_EDITOR
    [ContextMenu("Auto Assign Sea Sprites")]
    public void AutoAssignSpritesIfNull()
    {
        if (sandHeapSprite == null)
            sandHeapSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Sea/sandHeap-removebg-preview.png"
            );

        if (waterSprite == null)
            waterSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Sea/—Pngtree—seawater_7081885.png"
            );

        if (pearlSprite == null)
            pearlSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Sea/pearl.png"
            );

        if (bootsSprite == null)
            bootsSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Sea/boots.png"
            );

        if (crabSprite == null)
            crabSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Sea/—Pngtree—crab clipart clip art style_5566610.png"
            );

        if (backgroundSandSprite == null)
            backgroundSandSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Sea/sand.jpg"
            );
    }
#endif

    void OnGUI()
    {
        GUIStyle hudStyle = new GUIStyle(GUI.skin.box);

        hudStyle.fontSize = 20;
        hudStyle.fontStyle = FontStyle.Bold;
        hudStyle.normal.textColor = Color.white;
        hudStyle.alignment = TextAnchor.MiddleCenter;

        float panelWidth = 240f;
        float panelHeight = 48f;
        float rightMargin = 20f;
        float spacing = 10f;

        float startX = Screen.width - panelWidth - rightMargin;
        float currentY = 65f;

        // Pearls
        GUI.backgroundColor = new Color(0.1f, 0.4f, 0.8f, 0.85f);

        GUI.Box(
            new Rect(startX, currentY, panelWidth, panelHeight),
            $"💎 Pearls: {pearlsCount}",
            hudStyle
        );

        currentY += panelHeight + spacing;

        // Crabs
        Color crabColor = crabsCount >= 4
            ? new Color(0.9f, 0.2f, 0.2f, 0.9f)
            : new Color(0.7f, 0.3f, 0.1f, 0.85f);

        GUI.backgroundColor = crabColor;

        GUI.Box(
            new Rect(startX, currentY, panelWidth, panelHeight),
            $"🦀 Crabs: {crabsCount} / {maxCrabs}",
            hudStyle
        );

        currentY += panelHeight + spacing;

        // Wave Timer
        GUI.backgroundColor = new Color(0.1f, 0.6f, 0.7f, 0.85f);

        string waveText = isWaveActive
            ? "🌊 Wave Washing!"
            : $"🌊 Next Wave: {Mathf.CeilToInt(waveTimer)}s";

        GUI.Box(
            new Rect(startX, currentY, panelWidth, panelHeight),
            waveText,
            hudStyle
        );

        // Wave Progress Bar
        if (!isWaveActive)
        {
            float progress = Mathf.Clamp01(
                1f - (waveTimer / waveInterval)
            );

            GUI.backgroundColor = Color.cyan;

            GUI.Box(
                new Rect(
                    startX,
                    currentY + panelHeight + 3f,
                    panelWidth * progress,
                    8f
                ),
                GUIContent.none
            );
        }

        // Toast Message
        if (!string.IsNullOrEmpty(lastMessage) && !isGameOver)
        {
            GUIStyle msgStyle = new GUIStyle(GUI.skin.box);

            msgStyle.fontSize = 22;
            msgStyle.fontStyle = FontStyle.Bold;
            msgStyle.alignment = TextAnchor.MiddleCenter;
            msgStyle.normal.textColor = Color.yellow;

            GUI.backgroundColor = new Color(0f, 0f, 0f, 0.75f);

            GUI.Box(
                new Rect(
                    (Screen.width - 450) / 2f,
                    Screen.height - 65f,
                    450,
                    45
                ),
                lastMessage,
                msgStyle
            );
        }

        // Game Over Screen
        if (isGameOver)
        {
            GUI.backgroundColor = new Color(0f, 0f, 0f, 0.88f);

            GUI.Box(
                new Rect(0, 0, Screen.width, Screen.height),
                GUIContent.none
            );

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

            GUI.Label(
                new Rect(cx - 250, cy - 130, 500, 60),
                "GAME OVER",
                titleStyle
            );

            GUI.Label(
                new Rect(cx - 250, cy - 65, 500, 40),
                $"You were pinched by {maxCrabs} crabs!",
                infoStyle
            );

            GUI.Label(
                new Rect(cx - 250, cy - 25, 500, 40),
                $"💎 Total Pearls Collected: {pearlsCount}",
                infoStyle
            );

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button);

            btnStyle.fontSize = 22;
            btnStyle.fontStyle = FontStyle.Bold;

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f, 1f);

            if (GUI.Button(
                new Rect(cx - 130, cy + 30, 260, 50),
                "Play Again (R)",
                btnStyle))
            {
                RestartGame();
            }

            GUI.backgroundColor = new Color(0.25f, 0.55f, 0.85f, 1f);

            if (GUI.Button(
                new Rect(cx - 130, cy + 90, 260, 50),
                "Go to Home",
                btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("worldNew");
            }
        }
    }
}
