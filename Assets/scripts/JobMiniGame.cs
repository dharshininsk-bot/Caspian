using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Caspian Job Simulation: Excel Data Entry Mini-Game (Dark Mode & Adaptive Scaling).
/// 
/// Key Improvements:
/// 1. Dark Mode: Complete Excel Dark Theme (#181818, #252526, #107C41) with high-contrast text.
/// 2. Adaptive Scaling: Fixed layout height blowing up (childControlHeight = true). Active typing row 
///    is always pinned and visible above the status bar.
/// 3. Fully Visible Order Slip: Bottom-right instruction card is scaled and positioned so every single 
///    field (Customer ID, Name, Product, Amount, Timer Bar, Counter) is 100% visible with zero clipping.
/// 4. Tab / Shift+Tab navigation between cells and Enter key submission.
/// 5. 30-second timer per record with Top-Left Manager Yelling alert in Dark Red mode.
/// </summary>
[DisallowMultipleComponent]
public class JobMiniGame : MonoBehaviour
{
    [System.Serializable]
    public class CustomerRecord
    {
        public string customerId;
        public string customerName;
        public string product;
        public string amount;

        public CustomerRecord() { }

        public CustomerRecord(string id, string name, string prod, string amt)
        {
            customerId = id;
            customerName = name;
            product = prod;
            amount = amt;
        }
    }

    [Header("Game Configuration")]
    [Tooltip("Time limit per record in seconds before the manager yells (default 30s).")]
    public float recordTimeLimit = 30f;

    [Tooltip("Interval in seconds between manager yelling dialogue updates.")]
    public float yellingDialogueInterval = 4.5f;

    [Tooltip("If true, all dynamic UI elements are automatically constructed if not assigned in Inspector.")]
    public bool autoBuildDynamicUI = true;

    [Tooltip("Enable keyboard clicks, success dings, error thuds, and warning buzzers.")]
    public bool enableSoundEffects = true;

    [Header("UI Scaling")]
    [Tooltip("Overall scale multiplier for the popups and order slip card (default 1.0 = full 1080p scale).")]
    [Range(0.8f, 2.0f)]
    public float uiScaleMultiplier = 1.0f;

    [Header("Record Database (Leave empty for procedural records)")]
    public List<CustomerRecord> customRecords = new List<CustomerRecord>();

    [Header("Manager Dialogue Quotes (Yelling)")]
    public List<string> managerYellingQuotes = new List<string>()
    {
        "WHAT IS TAKING YOU SO LONG?! TYPE FASTER!",
        "ARE YOU SLEEPING AT YOUR DESK?! I'M NOT PAYING YOU TO STARE AT THE SCREEN!",
        "MY GRANDMOTHER TYPES SPREADSHEETS FASTER THAN THIS!",
        "THAT RECORD SHOULD HAVE BEEN ENTERED 30 SECONDS AGO! DO IT NOW!",
        "I CAN HEAR YOUR FINGERS MOVING LIKE TURTLES! PICK UP THE PACE!",
        "TIME IS MONEY, CASPIAN! GET BACK TO WORK OR YOU'RE FIRED!",
        "THE CLIENT HAS BEEN WAITING! DO I HAVE TO DO EVERYTHING MYSELF?!",
        "IF THIS SPREADSHEET ISN'T FILLED IN 10 SECONDS, YOU'RE WORKING THIS WEEKEND!"
    };

    [Header("Scene UI Containers (Auto-resolved if null)")]
    public Canvas targetCanvas;
    public RectTransform laptopScreenContainer;

    [Header("Excel Table References")]
    public TMP_InputField inputCustomerId;
    public TMP_InputField inputCustomerName;
    public TMP_InputField inputProduct;
    public TMP_InputField inputAmount;
    public Button submitButton;
    public Transform completedRowsContainer;
    public ScrollRect completedRowsScrollRect;
    public TextMeshProUGUI excelStatusBarText;

    [Header("Bottom-Right Record Card References")]
    public RectTransform recordCardPanel;
    public TextMeshProUGUI recordCustomerIdText;
    public TextMeshProUGUI recordCustomerNameText;
    public TextMeshProUGUI recordProductText;
    public TextMeshProUGUI recordAmountText;
    public Image timerFillBar;
    public TextMeshProUGUI timerLabelText;
    public TextMeshProUGUI completedCountText;

    [Header("Top-Left Manager Yelling References")]
    public RectTransform managerDialoguePanel;
    public TextMeshProUGUI managerQuoteText;
    public TextMeshProUGUI managerTimerWarningText;

    [Header("Optional Audio Clips")]
    public AudioClip typeSfx;
    public AudioClip correctSfx;
    public AudioClip errorSfx;
    public AudioClip managerYellSfx;

    // Runtime State
    private CustomerRecord currentRecord;
    private int completedRecordsCount = 0;
    private float currentRecordTimer = 0f;
    private bool isManagerYelling = false;
    private float nextYellTime = 0f;
    private AudioSource audioSource;
    private TMP_FontAsset cachedFont;
    private Vector3 managerOriginalPos;
    private bool isInitialized = false;

    // Dark Mode Theme Color Palette
    private static readonly Color DarkWindowBg = new Color(0.09f, 0.09f, 0.10f);        // #171719
    private static readonly Color DarkHeaderBg = new Color(0.15f, 0.15f, 0.17f);        // #26262B
    private static readonly Color DarkCellBg = new Color(0.12f, 0.12f, 0.14f);          // #1E1E23
    private static readonly Color DarkCellAltBg = new Color(0.10f, 0.10f, 0.12f);       // #1A1A1E
    private static readonly Color DarkInputBg = new Color(0.14f, 0.15f, 0.18f);         // #24262E
    private static readonly Color ExcelGreen = new Color(0.06f, 0.49f, 0.25f);          // #107C41
    private static readonly Color ExcelGreenBright = new Color(0.18f, 0.80f, 0.44f);    // #2ECC71
    private static readonly Color CardBgDark = new Color(0.08f, 0.10f, 0.12f, 0.96f);   // #141A1F
    private static readonly Color CardBorderDark = new Color(0.18f, 0.24f, 0.30f);      // #2E3D4D
    private static readonly Color AccentCyan = new Color(0.00f, 0.85f, 1.00f);          // #00E5FF
    private static readonly Color AccentGold = new Color(1.00f, 0.82f, 0.25f);          // #FFD140
    private static readonly Color TextSilver = new Color(0.85f, 0.85f, 0.87f);          // Light silver text

    // Procedural Sample Data Pools
    private static readonly string[] SampleFirstNames = { "Alice", "Marcus", "Sarah", "Elena", "David", "Chloe", "James", "Sophia", "Robert", "Emma", "Lucas", "Maya", "Daniel", "Olivia", "Ethan" };
    private static readonly string[] SampleLastNames = { "Walker", "Chen", "Connor", "Rostova", "Miller", "Bennett", "Wilson", "Martinez", "Taylor", "Watson", "Davis", "Anderson", "Clark", "White" };
    private static readonly string[] SampleProducts = { "Gaming Laptop", "Mechanical Keyboard", "Wireless Mouse", "4K Monitor", "Noise-Canceling Headset", "Graphic Tablet", "Ergonomic Chair", "USB-C Dock", "Webcam Pro", "Smart Speaker", "External SSD", "Desk Lamp" };
    private static readonly int[] SamplePrices = { 45, 89, 120, 160, 210, 350, 480, 599, 780, 950, 1250, 1499 };

    void Awake()
    {
        InitializeAudio();
        LoadFont();
        ResolveCanvasAndContainer();

        if (autoBuildDynamicUI)
        {
            // If any critical UI reference is missing, build/rebuild dynamic UI
            if (inputCustomerId == null || recordCardPanel == null || managerDialoguePanel == null)
            {
                BuildAllDynamicUI();
            }
            else
            {
                // Ensure popups are on top of other Canvas panels
                if (recordCardPanel != null) recordCardPanel.SetAsLastSibling();
                if (managerDialoguePanel != null) managerDialoguePanel.SetAsLastSibling();
            }
        }
    }

    void Start()
    {
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.RecordJobClockIn();
        }

        InitializeRecords();
        SetupInputEvents();
        SpawnNextRecord();
        isInitialized = true;
    }

    void Update()
    {
        if (!isInitialized) return;

        UpdateTimerAndManager();
        HandleKeyboardShortcuts();
        AnimateManagerShake();
    }

    // =========================================================================
    // INITIALIZATION & FONT HANDLING
    // =========================================================================

    private void LoadFont()
    {
        if (cachedFont == null)
        {
            cachedFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }
        if (cachedFont == null)
        {
            cachedFont = TMP_Settings.defaultFontAsset;
        }
    }

    private void InitializeAudio()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
    }

    private void InitializeRecords()
    {
        if (customRecords == null || customRecords.Count == 0)
        {
            customRecords = new List<CustomerRecord>()
            {
                new CustomerRecord("CUST-101", "Sarah Connor", "Gaming Laptop", "$1250"),
                new CustomerRecord("CUST-102", "Marcus Chen", "Mechanical Keyboard", "$120"),
                new CustomerRecord("CUST-103", "Elena Rostova", "4K Monitor", "$599"),
                new CustomerRecord("CUST-104", "David Miller", "Wireless Mouse", "$45"),
                new CustomerRecord("CUST-105", "Chloe Bennett", "Ergonomic Chair", "$350"),
                new CustomerRecord("CUST-106", "James Wilson", "USB-C Dock", "$89"),
                new CustomerRecord("CUST-107", "Sophia Martinez", "Noise-Canceling Headset", "$210"),
                new CustomerRecord("CUST-108", "Robert Taylor", "Webcam Pro", "$160")
            };
        }
    }

    // =========================================================================
    // GAMEPLAY LOOP & TIMER
    // =========================================================================

    private void SpawnNextRecord()
    {
        // Select next record
        if (completedRecordsCount < customRecords.Count)
        {
            currentRecord = customRecords[completedRecordsCount];
        }
        else
        {
            string id = "CUST-" + UnityEngine.Random.Range(200, 999);
            string name = SampleFirstNames[UnityEngine.Random.Range(0, SampleFirstNames.Length)] + " " +
                          SampleLastNames[UnityEngine.Random.Range(0, SampleLastNames.Length)];
            string prod = SampleProducts[UnityEngine.Random.Range(0, SampleProducts.Length)];
            string amt = "$" + SamplePrices[UnityEngine.Random.Range(0, SamplePrices.Length)];
            currentRecord = new CustomerRecord(id, name, prod, amt);
        }

        // Reset timer
        currentRecordTimer = 0f;

        // Dismiss manager yelling
        DismissManagerYelling();

        // Update Bottom-Right Record Card
        UpdateRecordCardUI();

        // Clear active Excel inputs & focus first cell
        ClearActiveInputs();
        FocusCustomerId();

        // Punch animation on Record Card
        if (recordCardPanel != null)
        {
            StartCoroutine(PunchScale(recordCardPanel, 1.05f, 0.2f));
        }

        UpdateStatusBar();
    }

    private void UpdateTimerAndManager()
    {
        currentRecordTimer += Time.deltaTime;

        // Update timer UI bar & text
        float remainingTime = Mathf.Max(0f, recordTimeLimit - currentRecordTimer);
        float fillRatio = Mathf.Clamp01((recordTimeLimit - currentRecordTimer) / recordTimeLimit);

        if (timerFillBar != null)
        {
            timerFillBar.fillAmount = fillRatio;
            if (currentRecordTimer < 18f)
                timerFillBar.color = ExcelGreenBright;
            else if (currentRecordTimer < 25f)
                timerFillBar.color = AccentGold;
            else
                timerFillBar.color = new Color(1f, 0.25f, 0.25f);
        }

        if (timerLabelText != null)
        {
            if (currentRecordTimer <= recordTimeLimit)
            {
                timerLabelText.text = $"Time Left: {remainingTime:F1}s";
                timerLabelText.color = currentRecordTimer > 20f ? new Color(1f, 0.4f, 0.4f) : TextSilver;
            }
            else
            {
                float overdue = currentRecordTimer - recordTimeLimit;
                timerLabelText.text = $"⚠️ OVERDUE: +{overdue:F1}s";
                timerLabelText.color = new Color(1f, 0.3f, 0.3f);
            }
        }

        // Check 30-second rule
        if (currentRecordTimer >= recordTimeLimit)
        {
            if (!isManagerYelling)
            {
                TriggerManagerYelling();
            }
            else
            {
                if (managerTimerWarningText != null)
                {
                    float overdue = currentRecordTimer - recordTimeLimit;
                    managerTimerWarningText.text = $"OVERDUE BY: +{overdue:F1}s!";
                }

                // Cycle yelling dialogue
                if (Time.time >= nextYellTime)
                {
                    CycleManagerYellQuote();
                    nextYellTime = Time.time + yellingDialogueInterval;
                }
            }
        }
    }

    private void TriggerManagerYelling()
    {
        isManagerYelling = true;
        nextYellTime = Time.time + yellingDialogueInterval;

        if (managerDialoguePanel != null)
        {
            managerDialoguePanel.gameObject.SetActive(true);
            managerOriginalPos = managerDialoguePanel.anchoredPosition;
            StartCoroutine(PunchScale(managerDialoguePanel, 1.1f, 0.25f));
        }

        CycleManagerYellQuote();
        PlayAudio(managerYellSfx, 750f, 0.4f);
    }

    private void CycleManagerYellQuote()
    {
        if (managerQuoteText != null && managerYellingQuotes.Count > 0)
        {
            int randomIndex = UnityEngine.Random.Range(0, managerYellingQuotes.Count);
            managerQuoteText.text = $"\"{managerYellingQuotes[randomIndex]}\"";
        }
    }

    private void DismissManagerYelling()
    {
        if (isManagerYelling)
        {
            isManagerYelling = false;
            if (managerDialoguePanel != null)
            {
                StartCoroutine(FadeOutManagerPanel());
            }
        }
    }

    private IEnumerator FadeOutManagerPanel()
    {
        if (managerQuoteText != null)
        {
            managerQuoteText.text = "\"FINALLY! Don't slack on the next one!\"";
        }
        yield return new WaitForSeconds(1.2f);
        if (managerDialoguePanel != null && !isManagerYelling)
        {
            managerDialoguePanel.gameObject.SetActive(false);
        }
    }

    private void AnimateManagerShake()
    {
        if (isManagerYelling && managerDialoguePanel != null)
        {
            float shakeX = UnityEngine.Random.Range(-2.5f, 2.5f);
            float shakeY = UnityEngine.Random.Range(-2.5f, 2.5f);
            managerDialoguePanel.anchoredPosition = managerOriginalPos + new Vector3(shakeX, shakeY, 0f);
        }
    }

    // =========================================================================
    // VALIDATION & ROW SUBMISSION
    // =========================================================================

    public void OnSubmitRow()
    {
        if (currentRecord == null) return;

        string inId = inputCustomerId != null ? inputCustomerId.text.Trim() : "";
        string inName = inputCustomerName != null ? inputCustomerName.text.Trim() : "";
        string inProduct = inputProduct != null ? inputProduct.text.Trim() : "";
        string inAmount = inputAmount != null ? inputAmount.text.Trim() : "";

        bool idMatches = string.Equals(inId, currentRecord.customerId.Trim(), StringComparison.OrdinalIgnoreCase);
        bool nameMatches = string.Equals(inName, currentRecord.customerName.Trim(), StringComparison.OrdinalIgnoreCase);
        bool prodMatches = string.Equals(inProduct, currentRecord.product.Trim(), StringComparison.OrdinalIgnoreCase);
        bool amtMatches = CompareAmount(inAmount, currentRecord.amount);

        if (idMatches && nameMatches && prodMatches && amtMatches)
        {
            // SUCCESS!
            PlayAudio(correctSfx, 980f, 0.2f);
            completedRecordsCount++;

            // Commit row to Excel spreadsheet
            AddCompletedRowToSpreadsheet(completedRecordsCount, currentRecord);

            // Award salary for completed record to central MoneyManager
            if (MoneyManager.Instance != null)
            {
                float rowSalary = 50f;
                if (!string.IsNullOrEmpty(currentRecord.amount))
                {
                    string clean = NormalizeAmountString(currentRecord.amount);
                    if (float.TryParse(clean, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out float parsed) && parsed > 0f)
                    {
                        rowSalary = parsed;
                    }
                }
                MoneyManager.Instance.AddMoney(rowSalary);
            }

            // Move to next record
            SpawnNextRecord();
        }
        else
        {
            // Typo or incomplete fields
            PlayAudio(errorSfx, 240f, 0.25f);
            HighlightIncorrectCells(idMatches, nameMatches, prodMatches, amtMatches);
        }
    }

    private bool CompareAmount(string input, string target)
    {
        if (string.Equals(input.Trim(), target.Trim(), StringComparison.OrdinalIgnoreCase))
            return true;

        string cleanIn = NormalizeAmountString(input);
        string cleanTarget = NormalizeAmountString(target);
        return string.Equals(cleanIn, cleanTarget, StringComparison.OrdinalIgnoreCase);
    }

    private string NormalizeAmountString(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        string s = val.Trim().Replace("$", "").Replace(",", "").Replace(" ", "");
        if (s.EndsWith(".00")) s = s.Substring(0, s.Length - 3);
        return s;
    }

    private void HighlightIncorrectCells(bool idOk, bool nameOk, bool prodOk, bool amtOk)
    {
        if (!idOk && inputCustomerId != null) StartCoroutine(FlashCellRed(inputCustomerId));
        if (!nameOk && inputCustomerName != null) StartCoroutine(FlashCellRed(inputCustomerName));
        if (!prodOk && inputProduct != null) StartCoroutine(FlashCellRed(inputProduct));
        if (!amtOk && inputAmount != null) StartCoroutine(FlashCellRed(inputAmount));
    }

    private IEnumerator FlashCellRed(TMP_InputField cell)
    {
        Image img = cell.GetComponent<Image>();
        if (img == null) yield break;

        Color original = img.color;
        img.color = new Color(0.6f, 0.15f, 0.15f); // Dark red highlight
        yield return new WaitForSeconds(0.4f);
        img.color = original;
    }

    private void AddCompletedRowToSpreadsheet(int rowNumber, CustomerRecord record)
    {
        if (completedRowsContainer == null) return;

        GameObject rowObj = new GameObject($"Row_{rowNumber}", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(Image));
        rowObj.transform.SetParent(completedRowsContainer, false);

        Image rowBg = rowObj.GetComponent<Image>();
        rowBg.color = rowNumber % 2 == 0 ? DarkCellBg : DarkCellAltBg;

        HorizontalLayoutGroup hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.spacing = 2;
        hlg.padding = new RectOffset(2, 2, 1, 1);

        LayoutElement leRow = rowObj.AddComponent<LayoutElement>();
        leRow.preferredHeight = 24;
        leRow.minHeight = 24;

        RectTransform rowRect = rowObj.GetComponent<RectTransform>();
        rowRect.sizeDelta = new Vector2(0, 24);

        // Row Index Label
        CreateSpreadsheetCellText(rowObj.transform, $"{rowNumber}", 28, TextAlignmentOptions.Center, new Color(0.5f, 0.5f, 0.55f), 10, false);
        // Col A: ID
        CreateSpreadsheetCellText(rowObj.transform, record.customerId, 105, TextAlignmentOptions.Left, AccentCyan, 11, true);
        // Col B: Name
        CreateSpreadsheetCellText(rowObj.transform, record.customerName, 130, TextAlignmentOptions.Left, Color.white, 11, true);
        // Col C: Product
        CreateSpreadsheetCellText(rowObj.transform, record.product, 120, TextAlignmentOptions.Left, AccentGold, 11, true);
        // Col D: Amount
        CreateSpreadsheetCellText(rowObj.transform, record.amount, 85, TextAlignmentOptions.Right, ExcelGreenBright, 11, true);
        // Status: OK
        CreateSpreadsheetCellText(rowObj.transform, "OK", 55, TextAlignmentOptions.Center, ExcelGreenBright, 10, false);

        // Flash green row feedback
        StartCoroutine(FlashRowSuccess(rowBg));

        // Auto-scroll to bottom of table
        if (completedRowsScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            completedRowsScrollRect.verticalNormalizedPosition = 0f;
        }
    }

    private IEnumerator FlashRowSuccess(Image rowBg)
    {
        Color orig = rowBg.color;
        rowBg.color = new Color(0.1f, 0.45f, 0.25f);
        yield return new WaitForSeconds(0.35f);
        rowBg.color = orig;
    }

    private void CreateSpreadsheetCellText(Transform parent, string text, float width, TextAlignmentOptions align, Color color, float fontSize, bool flexible)
    {
        GameObject cellObj = new GameObject("Cell", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        cellObj.transform.SetParent(parent, false);

        LayoutElement le = cellObj.GetComponent<LayoutElement>();
        le.preferredWidth = width;
        le.minWidth = width;
        if (flexible) le.flexibleWidth = 1f;

        TextMeshProUGUI tmp = cellObj.GetComponent<TextMeshProUGUI>();
        tmp.font = cachedFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
    }

    // =========================================================================
    // UI UPDATES & KEYBOARD NAVIGATION
    // =========================================================================

    private void UpdateRecordCardUI()
    {
        if (currentRecord == null) return;

        if (recordCustomerIdText != null) recordCustomerIdText.text = currentRecord.customerId;
        if (recordCustomerNameText != null) recordCustomerNameText.text = currentRecord.customerName;
        if (recordProductText != null) recordProductText.text = currentRecord.product;
        if (recordAmountText != null) recordAmountText.text = currentRecord.amount;

        if (completedCountText != null)
        {
            completedCountText.text = $"Done: {completedRecordsCount}";
        }
    }

    private void UpdateStatusBar()
    {
        if (excelStatusBarText != null)
        {
            excelStatusBarText.text = $"Ready  |  Records Entered: {completedRecordsCount}  |  100% Zoom";
        }
    }

    private void ClearActiveInputs()
    {
        if (inputCustomerId != null) inputCustomerId.text = "";
        if (inputCustomerName != null) inputCustomerName.text = "";
        if (inputProduct != null) inputProduct.text = "";
        if (inputAmount != null) inputAmount.text = "";
    }

    private void FocusCustomerId()
    {
        if (inputCustomerId != null)
        {
            inputCustomerId.Select();
            inputCustomerId.ActivateInputField();
        }
    }

    private void SetupInputEvents()
    {
        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnSubmitRow);
        }

        // Enter key inside inputs advances cell or submits
        if (inputCustomerId != null)
        {
            inputCustomerId.onSubmit.AddListener(_ => OnInputSubmit(inputCustomerId));
            inputCustomerId.onValueChanged.AddListener(_ => PlayTypingClick());
        }
        if (inputCustomerName != null)
        {
            inputCustomerName.onSubmit.AddListener(_ => OnInputSubmit(inputCustomerName));
            inputCustomerName.onValueChanged.AddListener(_ => PlayTypingClick());
        }
        if (inputProduct != null)
        {
            inputProduct.onSubmit.AddListener(_ => OnInputSubmit(inputProduct));
            inputProduct.onValueChanged.AddListener(_ => PlayTypingClick());
        }
        if (inputAmount != null)
        {
            inputAmount.onSubmit.AddListener(_ => OnInputSubmit(inputAmount));
            inputAmount.onValueChanged.AddListener(_ => PlayTypingClick());
        }
    }

    private void OnInputSubmit(TMP_InputField source)
    {
        bool allFilled = !string.IsNullOrEmpty(inputCustomerId?.text) &&
                         !string.IsNullOrEmpty(inputCustomerName?.text) &&
                         !string.IsNullOrEmpty(inputProduct?.text) &&
                         !string.IsNullOrEmpty(inputAmount?.text);

        if (allFilled || source == inputAmount)
        {
            OnSubmitRow();
        }
        else
        {
            AdvanceToNextCell(source);
        }
    }

    private void AdvanceToNextCell(TMP_InputField current)
    {
        if (current == inputCustomerId && inputCustomerName != null)
        {
            FocusInputField(inputCustomerName);
        }
        else if (current == inputCustomerName && inputProduct != null)
        {
            FocusInputField(inputProduct);
        }
        else if (current == inputProduct && inputAmount != null)
        {
            FocusInputField(inputAmount);
        }
        else if (current == inputAmount)
        {
            OnSubmitRow();
        }
    }

    private void HandleKeyboardShortcuts()
    {
        // Tab key navigation
        if (IsTabPressed())
        {
            bool shift = IsShiftPressed();
            if (EventSystem.current != null)
            {
                GameObject currentObj = EventSystem.current.currentSelectedGameObject;
                if (currentObj != null)
                {
                    if (currentObj == inputCustomerId?.gameObject)
                    {
                        if (shift) FocusInputField(inputAmount); else FocusInputField(inputCustomerName);
                    }
                    else if (currentObj == inputCustomerName?.gameObject)
                    {
                        if (shift) FocusInputField(inputCustomerId); else FocusInputField(inputProduct);
                    }
                    else if (currentObj == inputProduct?.gameObject)
                    {
                        if (shift) FocusInputField(inputCustomerName); else FocusInputField(inputAmount);
                    }
                    else if (currentObj == inputAmount?.gameObject)
                    {
                        if (shift) FocusInputField(inputProduct); else FocusInputField(inputCustomerId);
                    }
                }
                else
                {
                    FocusCustomerId();
                }
            }
        }

        // Global Enter submission if Amount input is selected
        if (IsEnterPressed())
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            {
                var sel = EventSystem.current.currentSelectedGameObject;
                if (sel == inputAmount?.gameObject)
                {
                    OnSubmitRow();
                }
            }
        }
    }

    private void FocusInputField(TMP_InputField field)
    {
        if (field != null)
        {
            field.Select();
            field.ActivateInputField();
        }
    }

    private bool IsTabPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            return UnityEngine.InputSystem.Keyboard.current.tabKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        try { return Input.GetKeyDown(KeyCode.Tab); } catch {}
#endif
        return false;
    }

    private bool IsShiftPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            return UnityEngine.InputSystem.Keyboard.current.leftShiftKey.isPressed ||
                   UnityEngine.InputSystem.Keyboard.current.rightShiftKey.isPressed;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        try { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } catch {}
#endif
        return false;
    }

    private bool IsEnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null)
        {
            return UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame ||
                   UnityEngine.InputSystem.Keyboard.current.numpadEnterKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        try { return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter); } catch {}
#endif
        return false;
    }

    // =========================================================================
    // AUDIO FEEDBACK & PROCEDURAL SYNTHESIZER
    // =========================================================================

    private void PlayTypingClick()
    {
        if (!enableSoundEffects) return;
        PlayAudio(typeSfx, 1200f, 0.035f);
    }

    private void PlayAudio(AudioClip clip, float proceduralFreq, float duration)
    {
        if (!enableSoundEffects || audioSource == null) return;

        if (clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
        else
        {
            AudioClip synthClip = CreateProceduralTone(proceduralFreq, duration);
            if (synthClip != null)
            {
                audioSource.PlayOneShot(synthClip);
            }
        }
    }

    private AudioClip CreateProceduralTone(float frequency, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        if (sampleCount <= 0) return null;

        float[] samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = 1f - ((float)i / sampleCount);
            samples[i] = Mathf.Sin(2 * Mathf.PI * frequency * t) * envelope * 0.2f;
        }

        AudioClip clip = AudioClip.Create("SynthTone", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private IEnumerator PunchScale(RectTransform target, float scaleFactor, float duration)
    {
        if (target == null) yield break;

        Vector3 originalScale = Vector3.one;
        Vector3 targetScale = originalScale * scaleFactor;

        float halfDuration = duration * 0.5f;
        float elapsed = 0f;

        while (elapsed < halfDuration)
        {
            if (target == null) yield break;
            elapsed += Time.deltaTime;
            target.localScale = Vector3.Lerp(originalScale, targetScale, elapsed / halfDuration);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            if (target == null) yield break;
            elapsed += Time.deltaTime;
            target.localScale = Vector3.Lerp(targetScale, originalScale, elapsed / halfDuration);
            yield return null;
        }

        if (target != null) target.localScale = originalScale;
    }

    // =========================================================================
    // DYNAMIC UI BUILDER (DARK MODE & ACCURATE PIXEL SCALING)
    // =========================================================================

    [ContextMenu("Build Dynamic UI Now")]
    public void BuildAllDynamicUI()
    {
        LoadFont();
        ResolveCanvasAndContainer();

        if (targetCanvas == null || laptopScreenContainer == null)
        {
            Debug.LogWarning("[JobMiniGame] Canvas or Laptop Container missing. Cannot build UI.");
            return;
        }

        // Clean previous UI to avoid stacking
        ClearDynamicUI();

        // 1. Build Excel Dark Mode Spreadsheet
        BuildExcelSpreadsheetUI();

        // 2. Build Bottom-Right Record Card (Instruction Slip)
        BuildRecordCardUI();

        // 3. Build Top-Left Manager Yelling Dialogue
        BuildManagerDialogueUI();
    }

    [ContextMenu("Clear Dynamic UI")]
    public void ClearDynamicUI()
    {
        ResolveCanvasAndContainer();

        if (laptopScreenContainer != null)
        {
            Transform existingExcel = laptopScreenContainer.Find("Excel_Window");
            if (existingExcel != null) SafeDestroy(existingExcel.gameObject);
        }

        if (targetCanvas != null)
        {
            Transform existingCard = targetCanvas.transform.Find("DynamicUI_RecordCard");
            if (existingCard != null) SafeDestroy(existingCard.gameObject);

            Transform existingBoss = targetCanvas.transform.Find("DynamicUI_ManagerDialogue");
            if (existingBoss != null) SafeDestroy(existingBoss.gameObject);
        }

        inputCustomerId = null;
        inputCustomerName = null;
        inputProduct = null;
        inputAmount = null;
        submitButton = null;
        completedRowsContainer = null;
        completedRowsScrollRect = null;
        excelStatusBarText = null;
        recordCardPanel = null;
        recordCustomerIdText = null;
        recordCustomerNameText = null;
        recordProductText = null;
        recordAmountText = null;
        timerFillBar = null;
        timerLabelText = null;
        completedCountText = null;
        managerDialoguePanel = null;
        managerQuoteText = null;
        managerTimerWarningText = null;
    }

    private void ResolveCanvasAndContainer()
    {
        if (targetCanvas == null)
        {
            targetCanvas = GetComponentInParent<Canvas>();
            if (targetCanvas == null)
            {
                targetCanvas = FindFirstObjectByType<Canvas>();
            }
        }

        // Ensure Canvas has CanvasScaler set to ScaleWithScreenSize
        if (targetCanvas != null)
        {
            CanvasScaler scaler = targetCanvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = targetCanvas.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
            else if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
        }

        if (laptopScreenContainer == null)
        {
            laptopScreenContainer = GetComponent<RectTransform>();
        }
    }

    // -------------------------------------------------------------------------
    // 1. Excel Dark Mode Spreadsheet UI Builder
    // -------------------------------------------------------------------------
    private void BuildExcelSpreadsheetUI()
    {
        // Add RectMask2D on laptop container so everything clips inside laptop bezel
        if (laptopScreenContainer.GetComponent<RectMask2D>() == null)
        {
            laptopScreenContainer.gameObject.AddComponent<RectMask2D>();
        }

        // Main Excel Window Root
        GameObject excelRoot = CreateUIGameObject("Excel_Window", laptopScreenContainer);
        RectTransform rtRoot = excelRoot.GetComponent<RectTransform>();
        rtRoot.anchorMin = Vector2.zero;
        rtRoot.anchorMax = Vector2.one;
        rtRoot.sizeDelta = Vector2.zero;
        rtRoot.anchoredPosition = Vector2.zero;

        Image bgImage = excelRoot.AddComponent<Image>();
        bgImage.color = DarkWindowBg;

        // Vertical Layout Group with STRICT height control
        VerticalLayoutGroup vlg = excelRoot.AddComponent<VerticalLayoutGroup>();
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = 0;

        // A. Title Bar (Excel Signature Green) - Height: 24px
        GameObject titleBar = CreateUIGameObject("TitleBar", excelRoot.transform);
        titleBar.AddComponent<Image>().color = ExcelGreen;
        LayoutElement leTitle = titleBar.AddComponent<LayoutElement>();
        leTitle.preferredHeight = 24;
        leTitle.minHeight = 24;

        TextMeshProUGUI titleText = CreateTMPText("TitleText", titleBar.transform, "AutoSave [ON]  |  Caspian_Orders_2026.xlsx - Excel", 11, Color.white, TextAlignmentOptions.Left);
        titleText.rectTransform.anchorMin = Vector2.zero;
        titleText.rectTransform.anchorMax = Vector2.one;
        titleText.rectTransform.offsetMin = new Vector2(8, 0);
        titleText.rectTransform.offsetMax = new Vector2(-10, 0);

        // B. Ribbon Tabs Bar - Height: 19px
        GameObject ribbon = CreateUIGameObject("Ribbon", excelRoot.transform);
        ribbon.AddComponent<Image>().color = DarkHeaderBg;
        LayoutElement leRibbon = ribbon.AddComponent<LayoutElement>();
        leRibbon.preferredHeight = 19;
        leRibbon.minHeight = 19;

        TextMeshProUGUI ribbonText = CreateTMPText("RibbonText", ribbon.transform, "File   Home   Insert   Page Layout   Formulas   Data   Review   View", 10, new Color(0.7f, 0.7f, 0.75f), TextAlignmentOptions.Left);
        ribbonText.rectTransform.anchorMin = Vector2.zero;
        ribbonText.rectTransform.anchorMax = Vector2.one;
        ribbonText.rectTransform.offsetMin = new Vector2(8, 0);
        ribbonText.rectTransform.offsetMax = Vector2.zero;

        // C. Formula Bar - Height: 22px
        GameObject formulaBar = CreateUIGameObject("FormulaBar", excelRoot.transform);
        formulaBar.AddComponent<Image>().color = DarkCellBg;
        LayoutElement leFormula = formulaBar.AddComponent<LayoutElement>();
        leFormula.preferredHeight = 22;
        leFormula.minHeight = 22;

        TextMeshProUGUI formulaText = CreateTMPText("FormulaText", formulaBar.transform, "  <color=#2ECC71>[A2]</color>   <i>fx</i>   <color=#BBBBBB>=RECORD_ENTRY()</color>", 11, new Color(0.6f, 0.6f, 0.65f), TextAlignmentOptions.Left);
        formulaText.rectTransform.anchorMin = Vector2.zero;
        formulaText.rectTransform.anchorMax = Vector2.one;
        formulaText.rectTransform.offsetMin = new Vector2(6, 0);
        formulaText.rectTransform.offsetMax = Vector2.zero;

        // D. Column Headers (A, B, C, D) - Height: 24px
        GameObject colHeaders = CreateUIGameObject("ColumnHeaders", excelRoot.transform);
        colHeaders.AddComponent<Image>().color = DarkHeaderBg;
        LayoutElement leHeaders = colHeaders.AddComponent<LayoutElement>();
        leHeaders.preferredHeight = 24;
        leHeaders.minHeight = 24;

        HorizontalLayoutGroup hlgHeaders = colHeaders.AddComponent<HorizontalLayoutGroup>();
        hlgHeaders.childControlWidth = true;
        hlgHeaders.childControlHeight = true;
        hlgHeaders.childForceExpandWidth = false;
        hlgHeaders.childForceExpandHeight = false;
        hlgHeaders.spacing = 2;
        hlgHeaders.padding = new RectOffset(2, 2, 1, 1);

        CreateSpreadsheetCellText(colHeaders.transform, "#", 28, TextAlignmentOptions.Center, new Color(0.6f, 0.6f, 0.65f), 10, false);
        CreateSpreadsheetCellText(colHeaders.transform, "A (Customer ID)", 105, TextAlignmentOptions.Center, Color.white, 10, true);
        CreateSpreadsheetCellText(colHeaders.transform, "B (Name)", 130, TextAlignmentOptions.Center, Color.white, 10, true);
        CreateSpreadsheetCellText(colHeaders.transform, "C (Product)", 120, TextAlignmentOptions.Center, Color.white, 10, true);
        CreateSpreadsheetCellText(colHeaders.transform, "D (Amount)", 85, TextAlignmentOptions.Center, Color.white, 10, true);
        CreateSpreadsheetCellText(colHeaders.transform, "Action", 55, TextAlignmentOptions.Center, Color.white, 10, false);

        // E. Completed Rows Area with ScrollRect - Flexible height
        GameObject scrollObj = CreateUIGameObject("CompletedRowsScrollView", excelRoot.transform);
        LayoutElement leScroll = scrollObj.AddComponent<LayoutElement>();
        leScroll.preferredHeight = 0;
        leScroll.flexibleHeight = 1f;
        leScroll.minHeight = 60;

        scrollObj.AddComponent<RectMask2D>();
        completedRowsScrollRect = scrollObj.AddComponent<ScrollRect>();
        completedRowsScrollRect.horizontal = false;
        completedRowsScrollRect.vertical = true;

        GameObject contentObj = CreateUIGameObject("Content", scrollObj.transform);
        RectTransform rtContent = contentObj.GetComponent<RectTransform>();
        rtContent.anchorMin = new Vector2(0, 1);
        rtContent.anchorMax = new Vector2(1, 1);
        rtContent.pivot = new Vector2(0.5f, 1f);
        rtContent.sizeDelta = new Vector2(0, 0);

        VerticalLayoutGroup vlgContent = contentObj.AddComponent<VerticalLayoutGroup>();
        vlgContent.childControlWidth = true;
        vlgContent.childControlHeight = false;
        vlgContent.childForceExpandWidth = true;
        vlgContent.childForceExpandHeight = false;
        vlgContent.spacing = 1;

        ContentSizeFitter csf = contentObj.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        completedRowsScrollRect.content = rtContent;
        completedRowsContainer = contentObj.transform;

        // F. Active Entry Row (The Typing Environment) - Height: 36px with 13px font
        GameObject activeRow = CreateUIGameObject("ActiveEntryRow", excelRoot.transform);
        activeRow.AddComponent<Image>().color = new Color(0.13f, 0.16f, 0.20f);
        LayoutElement leActive = activeRow.AddComponent<LayoutElement>();
        leActive.preferredHeight = 36;
        leActive.minHeight = 36;

        HorizontalLayoutGroup hlgActive = activeRow.AddComponent<HorizontalLayoutGroup>();
        hlgActive.childControlWidth = true;
        hlgActive.childControlHeight = true;
        hlgActive.childForceExpandWidth = false;
        hlgActive.childForceExpandHeight = false;
        hlgActive.spacing = 2;
        hlgActive.padding = new RectOffset(2, 2, 2, 2);

        // Row indicator
        CreateSpreadsheetCellText(activeRow.transform, ">>", 28, TextAlignmentOptions.Center, AccentCyan, 12, false);

        // 4 Dark Mode Input Fields with larger 13px font
        inputCustomerId = CreateCellInputField("Input_ID", activeRow.transform, 105, "ID...", true, 13);
        inputCustomerName = CreateCellInputField("Input_Name", activeRow.transform, 130, "Name...", true, 13);
        inputProduct = CreateCellInputField("Input_Product", activeRow.transform, 120, "Product...", true, 13);
        inputAmount = CreateCellInputField("Input_Amount", activeRow.transform, 85, "Amount...", true, 13);

        // Submit Button (Enter Row)
        GameObject btnObj = CreateUIGameObject("SubmitBtn", activeRow.transform);
        LayoutElement leBtn = btnObj.AddComponent<LayoutElement>();
        leBtn.preferredWidth = 55;
        leBtn.minWidth = 55;

        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = ExcelGreen;
        submitButton = btnObj.AddComponent<Button>();

        TextMeshProUGUI btnText = CreateTMPText("BtnText", btnObj.transform, "Enter", 11, Color.white, TextAlignmentOptions.Center);
        btnText.fontStyle = FontStyles.Bold;
        btnText.rectTransform.anchorMin = Vector2.zero;
        btnText.rectTransform.anchorMax = Vector2.one;
        btnText.rectTransform.offsetMin = Vector2.zero;
        btnText.rectTransform.offsetMax = Vector2.zero;

        // G. Status Bar (Bottom) - Height: 18px
        GameObject statusBar = CreateUIGameObject("StatusBar", excelRoot.transform);
        statusBar.AddComponent<Image>().color = new Color(0.05f, 0.35f, 0.18f);
        LayoutElement leStatus = statusBar.AddComponent<LayoutElement>();
        leStatus.preferredHeight = 18;
        leStatus.minHeight = 18;

        excelStatusBarText = CreateTMPText("StatusText", statusBar.transform, "Ready  |  Records Entered: 0  |  Dark Mode", 9, Color.white, TextAlignmentOptions.Left);
        excelStatusBarText.rectTransform.anchorMin = Vector2.zero;
        excelStatusBarText.rectTransform.anchorMax = Vector2.one;
        excelStatusBarText.rectTransform.offsetMin = new Vector2(8, 0);
        excelStatusBarText.rectTransform.offsetMax = Vector2.zero;
    }

    // -------------------------------------------------------------------------
    // 2. Bottom-Right Record Card (Order Slip / Instruction) - HIGH RES & VISIBLE
    // -------------------------------------------------------------------------
    private void BuildRecordCardUI()
    {
        GameObject cardRoot = CreateUIGameObject("DynamicUI_RecordCard", targetCanvas.transform);
        cardRoot.transform.SetAsLastSibling();
        recordCardPanel = cardRoot.GetComponent<RectTransform>();
        
        // Anchored to bottom-right with comfortable offset
        recordCardPanel.anchorMin = new Vector2(1f, 0f);
        recordCardPanel.anchorMax = new Vector2(1f, 0f);
        recordCardPanel.pivot = new Vector2(1f, 0f);
        recordCardPanel.sizeDelta = new Vector2(400, 260) * uiScaleMultiplier;
        recordCardPanel.anchoredPosition = new Vector2(-30, 30);

        // Sleek Dark Card Background
        Image cardBg = cardRoot.AddComponent<Image>();
        cardBg.color = CardBgDark;

        // Vertical Layout Group with STRICT control
        VerticalLayoutGroup vlg = cardRoot.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 12, 12);
        vlg.spacing = 5;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // 1. Header (28px) with 15px bold font
        GameObject headerObj = CreateUIGameObject("Header", cardRoot.transform);
        LayoutElement leH = headerObj.AddComponent<LayoutElement>();
        leH.preferredHeight = 28;
        leH.minHeight = 28;

        TextMeshProUGUI headerText = CreateTMPText("Title", headerObj.transform, "📋 INCOMING ORDER SLIP", 15, AccentCyan, TextAlignmentOptions.Left);
        headerText.fontStyle = FontStyles.Bold;
        headerText.rectTransform.anchorMin = Vector2.zero;
        headerText.rectTransform.anchorMax = Vector2.one;
        headerText.rectTransform.offsetMin = Vector2.zero;
        headerText.rectTransform.offsetMax = Vector2.zero;

        // 2. Fields (4 rows x 26px = 104px) with 14-16px font
        recordCustomerIdText = CreateFieldRow(cardRoot.transform, "Customer ID:", "CUST-101", AccentCyan, 14, 16);
        recordCustomerNameText = CreateFieldRow(cardRoot.transform, "Customer Name:", "Sarah Connor", Color.white, 14, 16);
        recordProductText = CreateFieldRow(cardRoot.transform, "Product:", "Gaming Laptop", AccentGold, 14, 16);
        recordAmountText = CreateFieldRow(cardRoot.transform, "Amount:", "$1,250", ExcelGreenBright, 14, 17);

        // 3. Timer Progress Bar (14px)
        GameObject timerBarBg = CreateUIGameObject("TimerBarBg", cardRoot.transform);
        LayoutElement leT = timerBarBg.AddComponent<LayoutElement>();
        leT.preferredHeight = 14;
        leT.minHeight = 14;
        timerBarBg.AddComponent<Image>().color = new Color(0.18f, 0.22f, 0.26f);

        GameObject timerFill = CreateUIGameObject("TimerFill", timerBarBg.transform);
        RectTransform rtFill = timerFill.GetComponent<RectTransform>();
        rtFill.anchorMin = Vector2.zero;
        rtFill.anchorMax = Vector2.one;
        rtFill.offsetMin = Vector2.zero;
        rtFill.offsetMax = Vector2.zero;

        timerFillBar = timerFill.AddComponent<Image>();
        timerFillBar.type = Image.Type.Filled;
        timerFillBar.fillMethod = Image.FillMethod.Horizontal;
        timerFillBar.fillOrigin = (int)Image.OriginHorizontal.Left;
        timerFillBar.fillAmount = 1f;
        timerFillBar.color = ExcelGreenBright;

        // 4. Footer (Timer & Counter) (24px)
        GameObject footerObj = CreateUIGameObject("Footer", cardRoot.transform);
        LayoutElement leF = footerObj.AddComponent<LayoutElement>();
        leF.preferredHeight = 24;
        leF.minHeight = 24;

        timerLabelText = CreateTMPText("TimerLabel", footerObj.transform, "Time Left: 30.0s", 13, TextSilver, TextAlignmentOptions.Left);
        timerLabelText.rectTransform.anchorMin = Vector2.zero;
        timerLabelText.rectTransform.anchorMax = new Vector2(0.6f, 1f);
        timerLabelText.rectTransform.offsetMin = Vector2.zero;
        timerLabelText.rectTransform.offsetMax = Vector2.zero;

        completedCountText = CreateTMPText("DoneLabel", footerObj.transform, "Done: 0", 13, new Color(0.6f, 0.6f, 0.65f), TextAlignmentOptions.Right);
        completedCountText.rectTransform.anchorMin = new Vector2(0.6f, 0f);
        completedCountText.rectTransform.anchorMax = Vector2.one;
        completedCountText.rectTransform.offsetMin = Vector2.zero;
        completedCountText.rectTransform.offsetMax = Vector2.zero;
    }

    private TextMeshProUGUI CreateFieldRow(Transform parent, string label, string defaultValue, Color valColor, float lblSize = 14, float valSize = 16)
    {
        GameObject row = CreateUIGameObject("Row", parent);
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 26;
        le.minHeight = 26;

        TextMeshProUGUI lblText = CreateTMPText("Label", row.transform, label, lblSize, new Color(0.70f, 0.72f, 0.78f), TextAlignmentOptions.Left);
        lblText.rectTransform.anchorMin = Vector2.zero;
        lblText.rectTransform.anchorMax = new Vector2(0.44f, 1f);
        lblText.rectTransform.offsetMin = Vector2.zero;
        lblText.rectTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI valText = CreateTMPText("Val", row.transform, defaultValue, valSize, valColor, TextAlignmentOptions.Left);
        valText.fontStyle = FontStyles.Bold;
        valText.rectTransform.anchorMin = new Vector2(0.44f, 0f);
        valText.rectTransform.anchorMax = Vector2.one;
        valText.rectTransform.offsetMin = Vector2.zero;
        valText.rectTransform.offsetMax = Vector2.zero;

        return valText;
    }

    // -------------------------------------------------------------------------
    // 3. Top-Left Manager Dialogue (Dark Red Alert) - HIGH RES & VISIBLE
    // -------------------------------------------------------------------------
    private void BuildManagerDialogueUI()
    {
        GameObject bossRoot = CreateUIGameObject("DynamicUI_ManagerDialogue", targetCanvas.transform);
        bossRoot.transform.SetAsLastSibling();
        managerDialoguePanel = bossRoot.GetComponent<RectTransform>();
        managerDialoguePanel.anchorMin = new Vector2(0f, 1f);
        managerDialoguePanel.anchorMax = new Vector2(0f, 1f);
        managerDialoguePanel.pivot = new Vector2(0f, 1f);
        managerDialoguePanel.sizeDelta = new Vector2(460, 160) * uiScaleMultiplier;
        managerDialoguePanel.anchoredPosition = new Vector2(30, -30);

        // Deep urgent red background
        Image bossBg = bossRoot.AddComponent<Image>();
        bossBg.color = new Color(0.20f, 0.04f, 0.06f, 0.96f);

        VerticalLayoutGroup vlg = bossRoot.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 10, 10);
        vlg.spacing = 5;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Top Alert Banner (26px)
        GameObject alertBanner = CreateUIGameObject("AlertBanner", bossRoot.transform);
        LayoutElement leBanner = alertBanner.AddComponent<LayoutElement>();
        leBanner.preferredHeight = 26;
        leBanner.minHeight = 26;

        TextMeshProUGUI alertTitle = CreateTMPText("Title", alertBanner.transform, "🚨 MANAGER ON THE LINE (FURIOUS)", 14, new Color(1f, 0.35f, 0.35f), TextAlignmentOptions.Left);
        alertTitle.fontStyle = FontStyles.Bold;
        alertTitle.rectTransform.anchorMin = Vector2.zero;
        alertTitle.rectTransform.anchorMax = Vector2.one;
        alertTitle.rectTransform.offsetMin = Vector2.zero;
        alertTitle.rectTransform.offsetMax = Vector2.zero;

        // Speech dialogue container (76px)
        GameObject speechObj = CreateUIGameObject("SpeechBubble", bossRoot.transform);
        speechObj.AddComponent<Image>().color = new Color(0.12f, 0.02f, 0.03f, 0.8f);
        LayoutElement leSpeech = speechObj.AddComponent<LayoutElement>();
        leSpeech.preferredHeight = 76;
        leSpeech.minHeight = 76;

        managerQuoteText = CreateTMPText("Quote", speechObj.transform, "\"WHAT IS TAKING YOU SO LONG?! TYPE FASTER!\"", 15, Color.white, TextAlignmentOptions.Center);
        managerQuoteText.fontStyle = FontStyles.Bold;
        managerQuoteText.rectTransform.anchorMin = Vector2.zero;
        managerQuoteText.rectTransform.anchorMax = Vector2.one;
        managerQuoteText.rectTransform.offsetMin = new Vector2(8, 6);
        managerQuoteText.rectTransform.offsetMax = new Vector2(-8, -6);

        // Warning Footer (22px)
        GameObject footerObj = CreateUIGameObject("WarningFooter", bossRoot.transform);
        LayoutElement leFoot = footerObj.AddComponent<LayoutElement>();
        leFoot.preferredHeight = 22;
        leFoot.minHeight = 22;

        managerTimerWarningText = CreateTMPText("OverdueText", footerObj.transform, "OVERDUE BY: +0.0s!", 13, AccentGold, TextAlignmentOptions.Center);
        managerTimerWarningText.rectTransform.anchorMin = Vector2.zero;
        managerTimerWarningText.rectTransform.anchorMax = Vector2.one;
        managerTimerWarningText.rectTransform.offsetMin = Vector2.zero;
        managerTimerWarningText.rectTransform.offsetMax = Vector2.zero;

        // Initially inactive until 30s passes
        bossRoot.SetActive(false);
    }

    // -------------------------------------------------------------------------
    // Helper Methods for Dark Mode UI Elements
    // -------------------------------------------------------------------------
    private GameObject CreateUIGameObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private TextMeshProUGUI CreateTMPText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment)
    {
        GameObject go = CreateUIGameObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = cachedFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.enableWordWrapping = true;
        tmp.raycastTarget = false;
        return tmp;
    }

    private TMP_InputField CreateCellInputField(string name, Transform parent, float width, string placeholder, bool flexible, float fontSize = 13)
    {
        GameObject fieldObj = CreateUIGameObject(name, parent);
        LayoutElement le = fieldObj.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.minWidth = width;
        if (flexible) le.flexibleWidth = 1f;

        // Dark cell background with subtle border
        Image bg = fieldObj.AddComponent<Image>();
        bg.color = DarkInputBg;

        // Text Area with RectMask2D
        GameObject textArea = CreateUIGameObject("Text Area", fieldObj.transform);
        RectTransform rtArea = textArea.GetComponent<RectTransform>();
        rtArea.anchorMin = Vector2.zero;
        rtArea.anchorMax = Vector2.one;
        rtArea.offsetMin = new Vector2(5, 2);
        rtArea.offsetMax = new Vector2(-5, -2);
        textArea.AddComponent<RectMask2D>();

        // Placeholder Text (muted gray)
        TextMeshProUGUI phText = CreateTMPText("Placeholder", textArea.transform, placeholder, fontSize - 1, new Color(0.50f, 0.50f, 0.55f), TextAlignmentOptions.Left);
        phText.fontStyle = FontStyles.Italic;
        phText.rectTransform.anchorMin = Vector2.zero;
        phText.rectTransform.anchorMax = Vector2.one;
        phText.rectTransform.offsetMin = Vector2.zero;
        phText.rectTransform.offsetMax = Vector2.zero;

        // User Input Text (bright white for clear reading)
        TextMeshProUGUI mainText = CreateTMPText("Text", textArea.transform, "", fontSize, Color.white, TextAlignmentOptions.Left);
        mainText.rectTransform.anchorMin = Vector2.zero;
        mainText.rectTransform.anchorMax = Vector2.one;
        mainText.rectTransform.offsetMin = Vector2.zero;
        mainText.rectTransform.offsetMax = Vector2.zero;

        // TMP_InputField Component
        TMP_InputField inputField = fieldObj.AddComponent<TMP_InputField>();
        inputField.textViewport = rtArea;
        inputField.textComponent = mainText;
        inputField.placeholder = phText;
        inputField.fontAsset = cachedFont;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        inputField.caretColor = AccentCyan;
        inputField.selectionColor = new Color(0f, 0.5f, 0.8f, 0.5f);

        return inputField;
    }

    private void SafeDestroy(GameObject obj)
    {
        if (obj == null) return;
        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }

    // =========================================================================
    // INSPECTOR TESTING HELPERS
    // =========================================================================

    public void TestNextRecord()
    {
        SpawnNextRecord();
    }

    public void TestTriggerManagerYell()
    {
        TriggerManagerYelling();
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(JobMiniGame))]
public class JobMiniGameEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        JobMiniGame game = (JobMiniGame)target;

        UnityEditor.EditorGUILayout.Space(14);
        UnityEditor.EditorGUILayout.LabelField("Dynamic UI Tools", UnityEditor.EditorStyles.boldLabel);

        UnityEditor.EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("🛠️ Build Dynamic UI (Dark Mode)", GUILayout.Height(30)))
        {
            game.BuildAllDynamicUI();
            UnityEditor.EditorUtility.SetDirty(game);
        }
        if (GUILayout.Button("🗑️ Clear Dynamic UI", GUILayout.Height(30)))
        {
            game.ClearDynamicUI();
            UnityEditor.EditorUtility.SetDirty(game);
        }
        UnityEditor.EditorGUILayout.EndHorizontal();

        if (Application.isPlaying)
        {
            UnityEditor.EditorGUILayout.Space(8);
            UnityEditor.EditorGUILayout.LabelField("Play Mode Testing", UnityEditor.EditorStyles.boldLabel);

            UnityEditor.EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("⏭️ Next Record"))
            {
                game.TestNextRecord();
            }
            if (GUILayout.Button("🚨 Trigger Manager Yelling"))
            {
                game.TestTriggerManagerYell();
            }
            UnityEditor.EditorGUILayout.EndHorizontal();
        }
    }
}
#endif
