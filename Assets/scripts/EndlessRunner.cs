using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Core Endless Runner Game Manager.
/// Features a self-contained, 100% gapless procedural ground system, jump-only collectible spawning,
/// difficulty scaling, game over state, and ultra-smooth stutter-free movement.
/// </summary>
public class EndlessRunner : MonoBehaviour
{
    [Header("Prefabs & References")]
    [Tooltip("Prefab for collectible Apple (with 3D Collider, Tag 'Apple')")]
    public GameObject applePrefab;

    [Tooltip("Prefab for Spike obstacle (with 3D Collider, Tag 'Spike')")]
    public GameObject spikePrefab;

    [Tooltip("The player frog Transform")]
    public Transform player;

    [Header("Ground System (Self-Contained)")]
    [Tooltip("When enabled, the script generates its own seamless, gapless procedural pixel-art ground and solid physics floor.")]
    public bool useProceduralGround = true;

    [Tooltip("Optional: Legacy ground platform A (will be auto-hidden if useProceduralGround is true)")]
    public Transform groundA;

    [Tooltip("Optional: Legacy ground platform B (will be auto-hidden if useProceduralGround is true)")]
    public Transform groundB;

    [Header("UI (Optional TMP references)")]
    public TMP_Text scoreText;
    public TMP_Text gameOverText;

    [Header("Speed & Difficulty Settings")]
    [Tooltip("Starting scrolling speed")]
    public float initialSpeed = 4f;

    [Tooltip("Maximum scrolling speed cap")]
    public float maxSpeed = 8f;

    [Tooltip("Speed increase rate per second")]
    public float speedIncreaseRate = 0.05f;

    [Header("Spawning Fair Spacing")]
    [Tooltip("Minimum world-space distance between consecutive obstacle spawns")]
    public float minSpawnDistance = 3.5f;

    [Tooltip("Maximum additional randomized world-space distance")]
    public float maxExtraDistance = 2.5f;

    [Tooltip("Floating height above the ground for jump apples (frog top is ~0.24, so 0.48 requires jumping)")]
    public float appleJumpHeight = 0.48f;

    // Public game state
    public static int score = 0;
    public static bool gameOver = false;

    // Internal physics & world metrics
    private float currentSpeed;
    private float groundTopY = -0.12f;
    private float gameplayZ = 0f;

    private float screenLeftX;
    private float screenRightX;
    private float spawnX;
    private float despawnX;

    private float spawnDistanceTimer = 0f;
    private float nextSpawnDistance = 3.5f;

    // Procedural visual ground slabs
    private Transform visualSlabA;
    private Transform visualSlabB;
    private float slabWidth;

    private readonly List<GameObject> activeObjects = new List<GameObject>();

    void Awake()
    {
        score = 0;
        gameOver = false;
        Time.timeScale = 1f;
    }

    void Start()
    {
        currentSpeed = initialSpeed;

        if (player != null)
        {
            gameplayZ = player.position.z;

            // Determine groundTopY directly from player's bottom edge so frog stands perfectly
            Collider pCol = player.GetComponent<Collider>();
            if (pCol != null)
            {
                groundTopY = pCol.bounds.min.y;
            }
        }

        // 1. Calculate camera world bounds
        CalculateCameraWorldBounds();

        // 2. Setup ground system (procedural, stutter-free, 100% gapless)
        if (useProceduralGround)
        {
            SetupProceduralGround();
        }
        else
        {
            SetupLegacyGround();
        }

        // 3. UI setup
        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(false);
        }
        UpdateScoreText();

        nextSpawnDistance = minSpawnDistance + 1f;
        spawnDistanceTimer = 0f;
    }

    void Update()
    {
        if (gameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartGame();
            }
            return;
        }

        // Gradually increase speed
        currentSpeed = Mathf.Min(currentSpeed + speedIncreaseRate * Time.deltaTime, maxSpeed);

        UpdateScoreText();

        // Move ground visuals and obstacles
        MoveGround();
        MoveSpawnedObjects();

        // Distance-based spawning
        float distanceCoveredThisFrame = currentSpeed * Time.deltaTime;
        spawnDistanceTimer += distanceCoveredThisFrame;

        if (spawnDistanceTimer >= nextSpawnDistance)
        {
            SpawnNextPattern();
            spawnDistanceTimer = 0f;
            nextSpawnDistance = minSpawnDistance + Random.Range(0f, maxExtraDistance);
        }
    }

    void CalculateCameraWorldBounds()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        float distance = Mathf.Abs(cam.transform.position.z - gameplayZ);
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
        screenLeftX = cam.transform.position.x - (frustumWidth * 0.5f);
        screenRightX = cam.transform.position.x + (frustumWidth * 0.5f);

        spawnX = screenRightX + 1.2f;
        despawnX = screenLeftX - 3.5f;
    }

    /// <summary>
    /// Creates a rock-solid, friction-free stationary collision floor under the player
    /// and two seamless visual scrolling ground slabs with crisp pixel-art grass & dirt.
    /// This eliminates 100% of the platform lag, friction drag, and visible gaps!
    /// </summary>
    void SetupProceduralGround()
    {
        // Hide legacy platforms if they were assigned
        if (groundA != null) groundA.gameObject.SetActive(false);
        if (groundB != null) groundB.gameObject.SetActive(false);

        // 1. Create rock-solid stationary physics floor (eliminates PhysX tree rebuilding lag!)
        GameObject floorObj = new GameObject("Procedural_PhysicsFloor");
        floorObj.tag = "Ground";
        floorObj.transform.position = new Vector3(0f, groundTopY - 0.5f, gameplayZ);

        BoxCollider floorCol = floorObj.AddComponent<BoxCollider>();
        floorCol.size = new Vector3(60f, 1.0f, 3.0f);

        PhysicsMaterial zeroFriction = new PhysicsMaterial("ZeroFriction")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounciness = 0f,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };
        floorCol.material = zeroFriction;

        if (player != null)
        {
            Collider pCol = player.GetComponent<Collider>();
            if (pCol != null) pCol.material = zeroFriction;
        }

        // 2. Generate seamless pixel-art grass & dirt texture
        Sprite groundSprite = CreatePixelArtGroundSprite();

        // 3. Create two visual scrolling slabs (each wide enough to span the screen)
        float screenSpan = screenRightX - screenLeftX;
        slabWidth = screenSpan + 2.0f; // e.g. 7-8 units wide

        visualSlabA = CreateVisualGroundSlab("Visual_Ground_A", groundSprite, slabWidth);
        visualSlabB = CreateVisualGroundSlab("Visual_Ground_B", groundSprite, slabWidth);

        float camX = Camera.main.transform.position.x;
        visualSlabA.position = new Vector3(camX, groundTopY, gameplayZ);
        visualSlabB.position = new Vector3(camX + slabWidth, groundTopY, gameplayZ);
    }

    Transform CreateVisualGroundSlab(string name, Sprite sprite, float width)
    {
        GameObject slab = new GameObject(name);
        slab.transform.position = new Vector3(0f, groundTopY, gameplayZ);

        SpriteRenderer sr = slab.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(width, 0.6f);
        sr.sortingOrder = -1; // Render behind player, spikes, and apples

        return slab.transform;
    }

    /// <summary>
    /// Generates a crisp, vibrant 64x32 pixel-art grass-and-dirt texture with NO transparency padding.
    /// </summary>
    Sprite CreatePixelArtGroundSprite()
    {
        int w = 64;
        int h = 32;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;

        Color topGrass = new Color(0.48f, 0.82f, 0.22f);    // Bright sunny green
        Color midGrass = new Color(0.30f, 0.69f, 0.18f);    // Lush green
        Color darkGrass = new Color(0.18f, 0.48f, 0.12f);   // Grass shadow
        Color baseDirt = new Color(0.45f, 0.31f, 0.23f);    // Earthy brown dirt
        Color darkDirt = new Color(0.35f, 0.23f, 0.17f);    // Dirt shadow / pebble
        Color lightDirt = new Color(0.55f, 0.39f, 0.30f);   // Dirt highlight

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                Color pixelColor;

                if (y >= 29)
                {
                    pixelColor = topGrass;
                }
                else if (y >= 26)
                {
                    pixelColor = midGrass;
                }
                else if (y >= 23)
                {
                    // Grass tufts dipping down into dirt
                    bool isTuft = (x % 8 == 2 || x % 8 == 3 || x % 8 == 6);
                    pixelColor = isTuft ? midGrass : darkGrass;
                }
                else if (y >= 21)
                {
                    bool isTuftTip = (x % 8 == 3);
                    pixelColor = isTuftTip ? darkGrass : baseDirt;
                }
                else
                {
                    // Dirt texture with subtle pixel pebbles
                    int pattern = (x * 7 + y * 13) % 17;
                    if (pattern == 0) pixelColor = darkDirt;
                    else if (pattern == 5) pixelColor = lightDirt;
                    else pixelColor = baseDirt;
                }

                tex.SetPixel(x, y, pixelColor);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 1f), 32, 0, SpriteMeshType.FullRect);
    }

    void SetupLegacyGround()
    {
        if (groundA == null || groundB == null) return;
        Collider cA = groundA.GetComponent<Collider>();
        Collider cB = groundB.GetComponent<Collider>();
        if (cA != null && cB != null)
        {
            groundTopY = cA.bounds.max.y;
            float rawWidth = cA.bounds.size.x;
            slabWidth = rawWidth * 0.85f;
            groundA.position = new Vector3(Camera.main.transform.position.x, groundA.position.y, gameplayZ);
            groundB.position = new Vector3(groundA.position.x + slabWidth, groundB.position.y, gameplayZ);
        }
    }

    void MoveGround()
    {
        float delta = currentSpeed * Time.deltaTime;

        if (useProceduralGround && visualSlabA != null && visualSlabB != null)
        {
            visualSlabA.position += Vector3.left * delta;
            visualSlabB.position += Vector3.left * delta;

            // When a slab moves completely past the left edge of the screen, snap it seamlessly to the other slab's right edge
            float resetX = screenLeftX - (slabWidth * 0.5f);

            if (visualSlabA.position.x < resetX)
            {
                visualSlabA.position = new Vector3(visualSlabB.position.x + slabWidth, visualSlabA.position.y, visualSlabA.position.z);
            }

            if (visualSlabB.position.x < resetX)
            {
                visualSlabB.position = new Vector3(visualSlabA.position.x + slabWidth, visualSlabB.position.y, visualSlabB.position.z);
            }
        }
        else if (groundA != null && groundB != null)
        {
            groundA.position += Vector3.left * delta;
            groundB.position += Vector3.left * delta;

            float resetX = screenLeftX - (slabWidth * 0.5f);
            if (groundA.position.x < resetX)
            {
                groundA.position = new Vector3(groundB.position.x + slabWidth, groundA.position.y, groundA.position.z);
            }
            if (groundB.position.x < resetX)
            {
                groundB.position = new Vector3(groundA.position.x + slabWidth, groundB.position.y, groundB.position.z);
            }
        }
    }

    /// <summary>
    /// Spawns safe, playable patterns where ALL apples require JUMPING to collect.
    /// </summary>
    void SpawnNextPattern()
    {
        if (spikePrefab == null && applePrefab == null) return;

        // Pattern selection:
        // 0 = Spike on ground (jump over spike)
        // 1 = High apple (must jump to collect)
        // 2 = Spike on ground + Apple floating directly above it (jump over spike AND collect apple)
        // 3 = Two consecutive apples in the air (requires jump timing)
        int pattern = Random.Range(0, 4);

        if (spikePrefab == null) pattern = 1;
        if (applePrefab == null) pattern = 0;

        switch (pattern)
        {
            case 0:
                SpawnSpike(spawnX);
                break;

            case 1:
                SpawnApple(spawnX, appleJumpHeight);
                break;

            case 2:
                GameObject spike = SpawnSpike(spawnX);
                float spikeH = 0.15f;
                if (spike != null)
                {
                    Collider c = spike.GetComponent<Collider>();
                    if (c != null) spikeH = c.bounds.size.y;
                }
                SpawnApple(spawnX, spikeH + 0.32f);
                break;

            case 3:
                SpawnApple(spawnX, appleJumpHeight);
                SpawnApple(spawnX + 0.6f, appleJumpHeight + 0.08f);
                break;
        }
    }

    GameObject SpawnSpike(float x)
    {
        if (spikePrefab == null) return null;

        GameObject spike = Instantiate(spikePrefab, new Vector3(x, groundTopY, gameplayZ), Quaternion.identity);
        Collider col = spike.GetComponent<Collider>();

        if (col != null)
        {
            col.isTrigger = true;
            float bottom = col.bounds.min.y;
            float offset = groundTopY - bottom;
            spike.transform.position += new Vector3(0f, offset, 0f);
        }

        activeObjects.Add(spike);
        return spike;
    }

    GameObject SpawnApple(float x, float heightAboveGround)
    {
        if (applePrefab == null) return null;

        GameObject apple = Instantiate(applePrefab, new Vector3(x, groundTopY + heightAboveGround, gameplayZ), Quaternion.identity);
        Collider col = apple.GetComponent<Collider>();

        if (col != null)
        {
            col.isTrigger = true;

            // Compact vertical size so running frog NEVER touches it, generous Z for alignment
            BoxCollider box = col as BoxCollider;
            if (box != null)
            {
                box.size = new Vector3(0.18f, 0.18f, 0.8f);
            }

            float bottom = col.bounds.min.y;
            float targetBottom = groundTopY + heightAboveGround;
            float offset = targetBottom - bottom;
            apple.transform.position += new Vector3(0f, offset, 0f);
        }

        activeObjects.Add(apple);
        return apple;
    }

    void MoveSpawnedObjects()
    {
        float delta = currentSpeed * Time.deltaTime;

        for (int i = activeObjects.Count - 1; i >= 0; i--)
        {
            GameObject obj = activeObjects[i];

            if (obj == null)
            {
                activeObjects.RemoveAt(i);
                continue;
            }

            obj.transform.position += Vector3.left * delta;

            // Fail-safe collection check:
            // ONLY collects if the player has actually jumped into the air!
            if (!gameOver && player != null && obj.CompareTag("Apple"))
            {
                bool playerInAir = player.position.y > (groundTopY + 0.08f);

                if (playerInAir)
                {
                    float dx = Mathf.Abs(obj.transform.position.x - player.position.x);
                    float dy = Mathf.Abs(obj.transform.position.y - player.position.y);

                    if (dx < 0.28f && dy < 0.28f)
                    {
                        AddScore();
                        Destroy(obj);
                        activeObjects.RemoveAt(i);
                        continue;
                    }
                }
            }

            if (obj.transform.position.x < despawnX)
            {
                Destroy(obj);
                activeObjects.RemoveAt(i);
            }
        }
    }

    public static void AddScore()
    {
        if (!gameOver)
        {
            score++;
        }
    }

    public static void EndGame()
    {
        gameOver = true;
    }

    void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = "Apples: " + score;
        }
    }

    void LateUpdate()
    {
        if (gameOver && gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);
        }
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnGUI()
    {
        if (scoreText == null)
        {
            GUIStyle scoreStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold
            };
            scoreStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(25, 20, 300, 50), "Apples: " + score, scoreStyle);
        }

        if (gameOver && gameOverText == null)
        {
            GUIStyle goStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            goStyle.normal.textColor = Color.red;

            GUIStyle subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter
            };
            subStyle.normal.textColor = Color.yellow;

            float cx = Screen.width / 2f;
            float cy = Screen.height / 2f;

            GUI.Label(new Rect(cx - 200, cy - 80, 400, 50), "GAME OVER", goStyle);
            GUI.Label(new Rect(cx - 200, cy - 25, 400, 30), "Press 'R' to Restart", subStyle);

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button);
            btnStyle.fontSize = 20;
            btnStyle.fontStyle = FontStyle.Bold;

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f, 1f);
            if (GUI.Button(new Rect(cx - 120, cy + 25, 240, 48), "Play Again (R)", btnStyle))
            {
                RestartGame();
            }

            GUI.backgroundColor = new Color(0.25f, 0.55f, 0.85f, 1f);
            if (GUI.Button(new Rect(cx - 120, cy + 85, 240, 48), "Go to Home", btnStyle))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("worldNew");
            }
        }
    }
}
