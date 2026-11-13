using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem; 
using TMPro;
using System.Collections.Generic;

public class RecordEntryManager : MonoBehaviour
{
    [System.Serializable]
    public struct RecordData
    {
        public string customerID;
        public string name;
        public string item;
        public float cost;
    }

    [Header("Game Configuration")]
    public int totalRowsInTable = 6;              
    public int recordsNeededToComplete = 12;      
    public float timeLimitPerRecord = 10f;        
    public float slowPenaltyAmount = 25f;         

    [Header("Audio Settings")]
    public AudioSource bgmSource;                 // AudioSource for looping background music
    public AudioClip backgroundMusic;             // Background music clip
    public AudioSource sfxSource;                 // AudioSource for sound effects
    public AudioClip managerWarningSound;         // Sound clip when the manager arrives

    [Header("Canvas References")]
    public GameObject instructionCanvas;          
    public GameObject dataEntryCanvas;            
    public GameObject bossCanvas;                 
    public GameObject endCanvas;                  

    [Header("Boss Yelling UI")]
    public TMP_Text bossDialogueText;             
    public RectTransform managerImageRect;        
    private bool isBossActive = false;

    [Header("End Canvas Financial Text")]
    public TMP_Text summaryEarningsText;          
    public TMP_Text summaryTaxText;               
    public TMP_Text summaryPenaltyText;           
    public TMP_Text summaryNetTakeHomeText;       

    [Header("UI Prompt / Warning Text (Bottom Right)")]
    public TMP_Text promptText;

    [Header("Table Input Fields (Assign size matching totalRowsInTable)")]
    public TMP_InputField[] snoInputs;
    public TMP_InputField[] customerIdInputs;
    public TMP_InputField[] nameInputs;
    public TMP_InputField[] itemInputs;
    public TMP_InputField[] costInputs;

    [Header("Character Limits")]
    public int snoCharLimit = 3;
    public int idCharLimit = 6;
    public int nameCharLimit = 10;
    public int itemCharLimit = 15;
    public int costCharLimit = 6;

    [Header("Table Display Settings")]
    [Tooltip("If true, clears the default 'Enter text...' placeholder text from cells so it doesn't overlap column dividers.")]
    public bool hidePlaceholders = true;

    // Data generation pools
    private string[] namePool = { "Alice", "Bob", "Charlie", "Diana", "Ethan", "Fiona", "Grace", "Liam", "Sophia", "Noah", "Emma", "Lucas", "Zoya", "Karan", "Priya" };
    private string[] itemPool = { "Console", "Car", "Dress", "Makeup", "Ticket", "CPU", "Phone", "Headset", "Jacket", "Camera", "Monitor" };
    private float[] costPool = { 50f, 75f, 100f, 120f, 150f, 200f, 250f, 350f, 500f, 600f, 750f };

    private List<RecordData> currentBatchRecords = new List<RecordData>();
    private int currentRowIndex = 0;
    private int totalCompletedRecords = 0;

    // Financial tracking
    private float totalEarnings = 0f;
    private float totalPenalties = 0f;
    private float recordTimer = 0f;
    private bool gameActive = false;
    private bool waitingForStartClick = true;

    // 20 Boss Yelling Dialogues
    private readonly string[] bossDialogues = new string[]
    {
        "Why is this table moving so slow?! Faster!",
        "Are you typing with your elbows?! Pick up the pace!",
        "I didn't hire a statue! Get those records in!",
        "My grandma types faster in her sleep!",
        "Look at this queue! Move, move, move!",
        "Errors cost money, but taking all day costs more!",
        "Is your keyboard broken or is it just you?!",
        "Stop daydreaming and start typing!",
        "We are losing customers while you stare at the screen!",
        "Unacceptable speed! Shape up right now!",
        "Do I need to check your pulse? Type faster!",
        "This is a business, not a retirement home!",
        "Tick-tock! Those records won't enter themselves!",
        "Focus! Every second you waste is lost profit!",
        "Less gazing, more typing!",
        "If you fall behind again, your paycheck takes the hit!",
        "Speed it up! The boss is watching you!",
        "What is taking so long on a simple record?!",
        "At this rate, we'll finish next year!",
        "Get moving! Accuracy AND speed!"
    };

    void Start()
    {
        ApplyCharacterLimits();
        FixInputFieldFormatting();
        PlayBackgroundMusic();
        
        // Register clock-in with central manager
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.RecordJobClockIn();
        }

        if (instructionCanvas) instructionCanvas.SetActive(true);
        if (dataEntryCanvas) dataEntryCanvas.SetActive(false);
        if (bossCanvas) bossCanvas.SetActive(false);
        if (endCanvas) endCanvas.SetActive(false);

        waitingForStartClick = true;
    }

    void PlayBackgroundMusic()
    {
        if (bgmSource != null && backgroundMusic != null)
        {
            bgmSource.clip = backgroundMusic;
            bgmSource.loop = true;
            bgmSource.Play();
        }
    }

    void Update()
    {
        if (waitingForStartClick)
        {
            bool clicked = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || 
                           (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
            
            if (clicked)
            {
                StartGameFromInstructions();
            }
            return;
        }

        // Only count timer if game is active AND boss is NOT currently on screen
        if (gameActive && !isBossActive)
        {
            recordTimer += Time.deltaTime;
            if (recordTimer >= timeLimitPerRecord)
            {
                TriggerBossYelling();
            }
        }

        // Manager image Z-axis jitter when boss is active
        if (isBossActive && managerImageRect != null)
        {
            float randomZ = Random.Range(-4f, 4f);
            Vector3 rot = managerImageRect.localEulerAngles;
            rot.z = randomZ;
            managerImageRect.localEulerAngles = rot;
        }
    }

    public void StartGameFromInstructions()
    {
        waitingForStartClick = false;
        if (instructionCanvas) instructionCanvas.SetActive(false);
        if (dataEntryCanvas) dataEntryCanvas.SetActive(true);

        totalCompletedRecords = 0;
        totalEarnings = 0f;
        totalPenalties = 0f;
        gameActive = true;

        GenerateNewBatch();
        ResetTable();
    }

    void ApplyCharacterLimits()
    {
        for (int i = 0; i < totalRowsInTable; i++)
        {
            if (i < snoInputs.Length && snoInputs[i]) snoInputs[i].characterLimit = snoCharLimit;
            if (i < customerIdInputs.Length && customerIdInputs[i]) customerIdInputs[i].characterLimit = idCharLimit;
            if (i < nameInputs.Length && nameInputs[i]) nameInputs[i].characterLimit = nameCharLimit;
            if (i < itemInputs.Length && itemInputs[i]) itemInputs[i].characterLimit = itemCharLimit;
            if (i < costInputs.Length && costInputs[i]) costInputs[i].characterLimit = costCharLimit;
        }
    }

    void GenerateNewBatch()
    {
        currentBatchRecords.Clear();
        int baseId = Random.Range(100, 900);

        for (int i = 0; i < totalRowsInTable; i++)
        {
            RecordData rec = new RecordData
            {
                customerID = (baseId + i).ToString(),
                name = namePool[Random.Range(0, namePool.Length)],
                item = itemPool[Random.Range(0, itemPool.Length)],
                cost = costPool[Random.Range(0, costPool.Length)]
            };
            currentBatchRecords.Add(rec);
        }
    }

    public void ResetTable()
    {
        currentRowIndex = 0;
        recordTimer = 0f;

        for (int i = 0; i < totalRowsInTable; i++)
        {
            ClearRow(i);
            SetRowInteractable(i, i == 0);
        }
        UpdatePrompt();

        if (totalRowsInTable > 0 && snoInputs.Length > 0 && snoInputs[0])
        {
            snoInputs[0].Select();
            snoInputs[0].ActivateInputField();
        }
    }

    void ClearRow(int rowIndex)
    {
        if (rowIndex < snoInputs.Length && snoInputs[rowIndex]) snoInputs[rowIndex].text = "";
        if (rowIndex < customerIdInputs.Length && customerIdInputs[rowIndex]) customerIdInputs[rowIndex].text = "";
        if (rowIndex < nameInputs.Length && nameInputs[rowIndex]) nameInputs[rowIndex].text = "";
        if (rowIndex < itemInputs.Length && itemInputs[rowIndex]) itemInputs[rowIndex].text = "";
        if (rowIndex < costInputs.Length && costInputs[rowIndex]) costInputs[rowIndex].text = "";
    }

    void SetRowInteractable(int rowIndex, bool isInteractable)
    {
        if (rowIndex < snoInputs.Length && snoInputs[rowIndex]) snoInputs[rowIndex].interactable = isInteractable;
        if (rowIndex < customerIdInputs.Length && customerIdInputs[rowIndex]) customerIdInputs[rowIndex].interactable = isInteractable;
        if (rowIndex < nameInputs.Length && nameInputs[rowIndex]) nameInputs[rowIndex].interactable = isInteractable;
        if (rowIndex < itemInputs.Length && itemInputs[rowIndex]) itemInputs[rowIndex].interactable = isInteractable;
        if (rowIndex < costInputs.Length && costInputs[rowIndex]) costInputs[rowIndex].interactable = isInteractable;
    }

    void UpdatePrompt()
    {
        if (currentRowIndex < currentBatchRecords.Count)
        {
            RecordData current = currentBatchRecords[currentRowIndex];
            int displaySno = currentRowIndex + 1;
            if (promptText != null)
            {
                promptText.text = $"S.no: {displaySno} | ID: {current.customerID} | Name: {current.name} | Item: {current.item} | Cost: {current.cost}";
            }
        }
        recordTimer = 0f; // Reset timer when moving to a new record row
    }

    void TriggerBossYelling()
    {
        isBossActive = true;
        totalPenalties += slowPenaltyAmount; 

        // Play the manager warning sound
        if (sfxSource != null && managerWarningSound != null)
        {
            sfxSource.PlayOneShot(managerWarningSound);
        }

        if (bossDialogueText != null)
        {
            string randomDialogue = bossDialogues[Random.Range(0, bossDialogues.Length)];
            bossDialogueText.text = $"<color=red>{randomDialogue}</color>";
        }

        if (bossCanvas != null)
        {
            bossCanvas.SetActive(true);
        }
    }

    // Automatically dismisses boss when a row is successfully submitted
    void DismissBoss()
    {
        isBossActive = false;
        recordTimer = 0f; 
        if (managerImageRect != null)
        {
            Vector3 rot = managerImageRect.localEulerAngles;
            rot.z = 0f;
            managerImageRect.localEulerAngles = rot;
        }
        if (bossCanvas != null)
        {
            bossCanvas.SetActive(false);
        }
    }

    public void SubmitCurrentRow()
    {
        if (!gameActive || currentRowIndex >= currentBatchRecords.Count) return;

        RecordData target = currentBatchRecords[currentRowIndex];
        string expectedSno = (currentRowIndex + 1).ToString();

        string userSno = (currentRowIndex < snoInputs.Length && snoInputs[currentRowIndex]) ? snoInputs[currentRowIndex].text.Trim() : "";
        string userId = (currentRowIndex < customerIdInputs.Length && customerIdInputs[currentRowIndex]) ? customerIdInputs[currentRowIndex].text.Trim() : "";
        string userName = (currentRowIndex < nameInputs.Length && nameInputs[currentRowIndex]) ? nameInputs[currentRowIndex].text.Trim() : "";
        string userItem = (currentRowIndex < itemInputs.Length && itemInputs[currentRowIndex]) ? itemInputs[currentRowIndex].text.Trim() : "";
        string userCost = (currentRowIndex < costInputs.Length && costInputs[currentRowIndex]) ? costInputs[currentRowIndex].text.Trim() : "";

        bool isSnoCorrect = string.Equals(userSno, expectedSno, System.StringComparison.OrdinalIgnoreCase);
        bool isIdCorrect = string.Equals(userId, target.customerID, System.StringComparison.OrdinalIgnoreCase);
        bool isNameCorrect = string.Equals(userName, target.name, System.StringComparison.OrdinalIgnoreCase);
        bool isItemCorrect = string.Equals(userItem, target.item, System.StringComparison.OrdinalIgnoreCase);
        bool isCostCorrect = string.Equals(userCost, target.cost.ToString(), System.StringComparison.OrdinalIgnoreCase);

        if (isSnoCorrect && isIdCorrect && isNameCorrect && isItemCorrect && isCostCorrect)
        {
            // If the boss was currently yelling at you, successful row entry makes him go away!
            if (isBossActive)
            {
                DismissBoss();
            }

            totalEarnings += target.cost;
            totalCompletedRecords++;
            SetRowInteractable(currentRowIndex, false);
            currentRowIndex++;

            if (totalCompletedRecords >= recordsNeededToComplete)
            {
                TriggerEndScreen();
                return;
            }

            if (currentRowIndex < totalRowsInTable && currentRowIndex < currentBatchRecords.Count)
            {
                SetRowInteractable(currentRowIndex, true);
                if (snoInputs[currentRowIndex])
                {
                    snoInputs[currentRowIndex].Select();
                    snoInputs[currentRowIndex].ActivateInputField();
                }
                UpdatePrompt();
            }
            else
            {
                GenerateNewBatch();
                ResetTable();
            }
        }
        else
        {
            int displaySno = currentRowIndex + 1;
            if (promptText != null)
            {
                promptText.text = "<color=red>Entry wrong. Check again</color>\n" +
                                  $"S.no: {displaySno} | ID: {target.customerID} | Name: {target.name} | Item: {target.item} | Cost: {target.cost}";
            }
        }
    }

    private bool hasRecordedPaycheck = false;

    void TriggerEndScreen()
    {
        if (hasRecordedPaycheck) return;
        hasRecordedPaycheck = true;

        gameActive = false;
        
        // Stop background music when the game ends (optional)
        if (bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.Stop();
        }

        if (instructionCanvas) instructionCanvas.SetActive(false);
        if (bossCanvas) bossCanvas.SetActive(false);
        if (dataEntryCanvas) dataEntryCanvas.SetActive(false);
        if (endCanvas) endCanvas.SetActive(true);

        float baseSalary = MoneyManager.Instance != null ? MoneyManager.Instance.GetCurrentDecadeSalary() : 150f;
        bool isLate = MoneyManager.Instance != null && MoneyManager.Instance.IsLateForJob;
        float latePenalty = isLate ? (MoneyManager.Instance != null ? MoneyManager.Instance.GetLateJobPenalty() : 50f) : 0f;

        float netTakeHome = Mathf.Max(0f, baseSalary - latePenalty - totalPenalties);

        if (summaryEarningsText) summaryEarningsText.text = $"Base Salary:         AU {baseSalary:F0}";
        if (summaryTaxText) summaryTaxText.text = isLate ? $"Late Clock-in:      -AU {latePenalty:F0} (LATE!)" : $"Clock-in Status:     ON TIME (+AU 0)";
        if (summaryPenaltyText) summaryPenaltyText.text =      $"Slow Typing Penalties: -AU {totalPenalties:F0}";
        if (summaryNetTakeHomeText) summaryNetTakeHomeText.text = $"Net Take Home:       AU {netTakeHome:F0}";

        // Award net take home paycheck to the central MoneyManager
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.RecordJobCompleted();
            if (netTakeHome > 0f)
            {
                MoneyManager.Instance.AddMoney(netTakeHome);
                Debug.Log($"[Job] Caspian received net salary: AU {netTakeHome:F0}. Central Balance: {MoneyManager.Instance.FormatMoney(MoneyManager.Instance.CurrentMoney)}");
            }
            // Job play drains spirit — scales up per decade (50 → 75 → 100 → 125)
            MoneyManager.Instance.DrainSpiritForJob();
        }
    }

    private void OnDestroy()
    {
        // Whatever they completed so far will be saved if completed
        if (!hasRecordedPaycheck && totalCompletedRecords >= recordsNeededToComplete)
        {
            TriggerEndScreen();
        }
    }
}