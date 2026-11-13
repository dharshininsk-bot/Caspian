using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Central Life, Economy & Decade Cycle Manager for Caspian.
/// Includes integrated Loan Management system (10, 20, 30 Year terms mapped to 1, 2, 3 cycles,
/// next-decade repayment grace period, installments, cycle start warnings, left/right notification timers,
/// credit score penalties, defaults, and retirement settlement).
/// </summary>
[DisallowMultipleComponent]
public class MoneyManager : MonoBehaviour
{
    private static MoneyManager instance;

    public static MoneyManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<MoneyManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("[MoneyManager]");
                    instance = go.AddComponent<MoneyManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }

    // =========================================================================
    // INSPECTOR CONFIGURATION: STARTING STATS & THRESHOLDS
    // =========================================================================
    [Header("Starting Stats (User Configurable)")]
    [Tooltip("Starting currency in AU (default 100 AU).")]
    [SerializeField] private float startingMoney = 100f;

    [Tooltip("Starting mental health / spirit (default 100).")]
    [SerializeField] private float startingSpirit = 100f;

    [Tooltip("Starting age in years (default 25 yrs).")]
    [SerializeField] private int startingAge = 25;

    [Tooltip("Starting credit score (default 780).")]
    [SerializeField] private int startingCreditScore = 780;

    [Header("Warning Thresholds")]
    [Tooltip("Money threshold in AU. Below this, prompts player to avail bank loan (default 50 AU).")]
    [SerializeField] private float thresholdMoney = 50f;

    [Tooltip("Spirit threshold. Below this, triggers emergency therapist popup (default 20).")]
    [SerializeField] private float thresholdSpirit = 20f;

    [Header("Decade Cycles & Timers")]
    [Tooltip("Duration of each decade in seconds (default 180s = 3 minutes).")]
    [SerializeField] public float cycleDurationSeconds = 180f;

    [Tooltip("Window in seconds at the start of each decade to clock in to Job (default 20s).")]
    [SerializeField] private float firstMinuteJobWindowSeconds = 20f;

    [Tooltip("Total number of 10-year decades before retirement (default 3 decades).")]
    [SerializeField] private int totalDecades = 3;

    [Tooltip("Years added per cycle (default 10 years).")]
    [SerializeField] private int yearsPerDecade = 10;

    [Header("Salary Progression (Per Decade)")]
    [SerializeField] private float[] decadeSalaries = new float[] { 150f, 320f, 500f, 700f };
    [SerializeField] private float[] decadeLatePenalties = new float[] { 50f, 75f, 100f, 150f };

    [Header("Shop & Inflation (Per Decade)")]
    [SerializeField] private float[] decadeGameCosts = new float[] { 200f, 250f, 320f, 400f };

    [Header("Spirit Drain & Therapy")]
    [SerializeField] private float passiveSpiritDrainPerSecond = 0f;
    [SerializeField] private float therapistCost = 200f;
    [SerializeField] private float therapistRestoreAmount = 100f;

    [Header("Currency & Text Formatting")]
    [SerializeField] private string currencySymbol = "AU ";

    [Header("Customizable UI Images (Optional Replacement Sprites)")]
    public Sprite customTherapistPopupSprite;
    public Sprite customDecadeTransitionSprite;
    public Sprite customRetirementSprite;
    public Sprite customLowFundsSprite;

    [Header("Retirement Home Canvas (Scene UI)")]
    [Tooltip("Assign the 'Home' Canvas from the scene (auto-found by name 'Home' if left empty).")]
    public GameObject homeRetirementCanvas;
    [Tooltip("Assign the 'Panel' Image inside Home Canvas (auto-found if left empty).")]
    public Image homePanelImage;
    [Tooltip("Assign the 'Score' TextMeshProUGUI inside Home Canvas (auto-found if left empty).")]
    public TextMeshProUGUI homeScoreText;
    [Tooltip("Assign the 'Remarks' TextMeshProUGUI inside Home Canvas (auto-found if left empty).")]
    public TextMeshProUGUI homeRemarksText;
    [Tooltip("Assign the Retry Button inside Home Canvas (auto-found if left empty).")]
    public Button homeRetryButton;

    // =========================================================================
    // RUNTIME STATE
    // =========================================================================
    [Header("Live State (Read-Only)")]
    [SerializeField] private float currentMoney = 100f;
    [SerializeField] private float currentSpirit = 100f;
    [SerializeField] private int currentAge = 25;
    [SerializeField] private int currentCreditScore = 780;
    [SerializeField] private int currentDecadeIndex = 0;
    [SerializeField] private float decadeTimer = 180f;
    [SerializeField] private bool isDecadeRunning = true;
    [SerializeField] private bool hasClockedInThisDecade = false;
    [SerializeField] private bool isLateForJob = false;
    [SerializeField] private bool isTherapistModalOpen = false;
    [SerializeField] private bool isLowFundsAlertOpen = false;
    private bool hasDismissedLowFundsThisThreshold = false;
    [SerializeField] private bool isGameOver = false;
    private bool isRestarting = false;

    // =========================================================================
    // LOAN SYSTEM STATE
    // =========================================================================
    [Header("Active Loan State")]
    [SerializeField] private bool hasActiveLoan = false;
    [SerializeField] private float activeLoanPrincipal = 0f;
    [SerializeField] private float activeLoanTotalAmount = 0f;
    [SerializeField] private float activeLoanRemainingBalance = 0f;
    [SerializeField] private int loanTotalCycles = 0; // 1 for 10yr, 2 for 20yr, 3 for 30yr
    [SerializeField] private int loanCyclesRemaining = 0;
    [SerializeField] private float currentInstallmentAmount = 0f;
    [SerializeField] private bool hasPaidInstallmentThisCycle = false;
    [SerializeField] private bool isPermanentlyBarredFromLoans = false;

    // Grace period & Retirement debt tracking
    [SerializeField] private int loanOriginatedDecadeIndex = -1;
    [SerializeField] private bool hasUnpaidLoanAfterRetirement = false;

    // Loan Notification & Dismissal Timers
    private bool isLoanNotificationDismissed = false;
    private float loanDismissTimer = 0f;
    private bool isLoanReminderOnRight = false;
    private float loanRightReminderTimer = 0f;

    // Public Getters for Loan & Credit
    public bool HasActiveLoan => hasActiveLoan;
    public int CurrentCreditScore => currentCreditScore;
    public bool IsPermanentlyBarredFromLoans => isPermanentlyBarredFromLoans || currentCreditScore < 50;
    public bool CanTakeLoan => !IsPermanentlyBarredFromLoans && !hasActiveLoan;
    public float ActiveLoanPrincipal => activeLoanPrincipal;
    public float ActiveLoanRemainingBalance => activeLoanRemainingBalance;
    public float CurrentInstallmentAmount => currentInstallmentAmount;
    public int LoanCyclesRemaining => loanCyclesRemaining;
    public int LoanTotalCycles => loanTotalCycles;
    public bool HasPaidInstallmentThisCycle => hasPaidInstallmentThisCycle;

    /// <summary>
    /// True during the decade in which the loan was taken (repayment starts in the next decade).
    /// </summary>
    public bool IsInLoanGraceDecade => hasActiveLoan && currentDecadeIndex <= loanOriginatedDecadeIndex;

    /// <summary>
    /// True if the player reached retirement with an active loan that they could not afford to settle in one go.
    /// </summary>
    public bool HasUnpaidLoanAfterRetirement => hasUnpaidLoanAfterRetirement;

    // =========================================================================
    // PERSISTENT BANK DATA STORAGE (Synced with BankManager)
    // =========================================================================
    [System.Serializable]
    public class BankRecord
    {
        public int product;
        public float amount;
        public int durationYears;
        public float interestRate;
        public float calculatedValue;
        public string status;
        public string details;
        public string timestamp;

        public BankRecord() { }

        public BankRecord(int prod, float amt, int tenure, float rate, float calcVal, string stat, string det = "", string time = "Just Now")
        {
            product = prod;
            amount = amt;
            durationYears = tenure;
            interestRate = rate;
            calculatedValue = calcVal;
            status = stat;
            details = det;
            timestamp = time;
        }
    }

    [Header("Persistent Bank Data")]
    [SerializeField] private List<BankRecord> savedFdHistory = new List<BankRecord>();
    [SerializeField] private List<BankRecord> savedLoanHistory = new List<BankRecord>();
    [SerializeField] private List<BankRecord> savedEmergencyHistory = new List<BankRecord>();
    [SerializeField] private float savedActiveFdAmount = 0f;
    [SerializeField] private float savedActiveEmergencyAmount = 0f;
    [SerializeField] private bool hasSavedBankData = false;

    public bool HasSavedBankData => hasSavedBankData;
    public List<BankRecord> SavedFdHistory => savedFdHistory;
    public List<BankRecord> SavedLoanHistory => savedLoanHistory;
    public List<BankRecord> SavedEmergencyHistory => savedEmergencyHistory;
    public float SavedActiveFdAmount => savedActiveFdAmount;
    public float SavedActiveEmergencyAmount => savedActiveEmergencyAmount;

    public void SaveBankState(
        List<BankRecord> fdHist,
        List<BankRecord> loanHist,
        List<BankRecord> emgHist,
        float activeFd,
        float activeEmg)
    {
        savedFdHistory = new List<BankRecord>(fdHist);
        savedLoanHistory = new List<BankRecord>(loanHist);
        savedEmergencyHistory = new List<BankRecord>(emgHist);
        savedActiveFdAmount = activeFd;
        savedActiveEmergencyAmount = activeEmg;
        hasSavedBankData = true;
    }

    public void AppendLoanHistoryRecord(BankRecord record)
    {
        savedLoanHistory.Insert(0, record);
        hasSavedBankData = true;
        OnLoanStateUpdated?.Invoke();
    }

    // Active Bank Fixed Deposits
    [System.Serializable]
    public class InvestmentRecord
    {
        public float principal;
        public int tenureYears;
        public float annualRate;
        public float maturityValue;
        public int startAge;
        public int matureAge;
        public bool hasMatured;
    }
    [SerializeField] private List<InvestmentRecord> activeInvestments = new List<InvestmentRecord>();
    public List<InvestmentRecord> ActiveInvestments => activeInvestments;

    public void CheckAndRefreshMaturedInvestments()
    {
        float totalMaturedPayout = 0f;
        for (int i = 0; i < activeInvestments.Count; i++)
        {
            var inv = activeInvestments[i];
            if (!inv.hasMatured && currentAge >= inv.matureAge)
            {
                inv.hasMatured = true;
                totalMaturedPayout += inv.maturityValue;

                // Update matching record in savedFdHistory
                for (int j = 0; j < savedFdHistory.Count; j++)
                {
                    var r = savedFdHistory[j];
                    if (r.status == "ACTIVE" && Mathf.Approximately(r.amount, inv.principal) && r.durationYears == inv.tenureYears)
                    {
                        r.status = "MATURED";
                        r.details = $"Matured at Age {inv.matureAge} (+{FormatMoney(inv.maturityValue - inv.principal)})";
                        break;
                    }
                }
            }
        }

        // Recalculate remaining active FD amount
        float remainingActiveFd = 0f;
        for (int j = 0; j < savedFdHistory.Count; j++)
        {
            if (savedFdHistory[j].status == "ACTIVE")
            {
                remainingActiveFd += savedFdHistory[j].amount;
            }
        }
        savedActiveFdAmount = remainingActiveFd;

        if (totalMaturedPayout > 0f)
        {
            currentMoney += totalMaturedPayout;
            totalInvestmentPayouts += totalMaturedPayout;
            OnMoneyChanged?.Invoke(currentMoney);
        }
    }

    // Career & Statistics
    private float totalLifetimeEarnings = 0f;
    private float totalWorkEarnings = 0f;
    private float totalInvestmentPayouts = 0f;
    private int completedJobShifts = 0;
    private int onTimeClockIns = 0;
    private int lateClockIns = 0;
    private int therapistVisits = 0;
    private bool hasRetired = false;

    // Events
    public static event Action<float> OnMoneyChanged;
    public static event Action<float> OnSpiritChanged;
    public static event Action<int> OnAgeChanged;
    public static event Action<int> OnDecadeChanged;
    public static event Action<int> OnCreditScoreChanged;
    public static event Action OnLoanStateUpdated;

    public float CurrentMoney => currentMoney;
    public float CurrentSpirit => currentSpirit;
    public int CurrentAge => currentAge;
    public int CurrentDecadeIndex => currentDecadeIndex;
    public float DecadeTimeRemaining => Mathf.Max(0f, decadeTimer);
    public string CurrencySymbol => currencySymbol;
    public bool IsLateForJob => isLateForJob;
    public bool HasClockedInThisDecade => hasClockedInThisDecade;
    public bool IsGameOver => isGameOver;

    // Audio & Procedural Sound Synthesizer
    private AudioSource audioSource;

    // Overlay UI GameObjects (Built dynamically)
    private Canvas persistentHUDCanvas;
    private GameObject hudContainer;
    private TextMeshProUGUI hudAgeText;
    private TextMeshProUGUI hudTimerText;
    private TextMeshProUGUI hudMoneyText;
    private TextMeshProUGUI hudSpiritText;
    private RectTransform timerTransform;
    private Vector2 timerBaseAnchoredPos;

    // Popups & Banners
    private GameObject jobPromptBanner;
    private TextMeshProUGUI jobPromptText;

    private GameObject loanBannerLeft;
    private TextMeshProUGUI loanBannerLeftText;

    private GameObject loanBannerRight;
    private TextMeshProUGUI loanBannerRightText;

    private GameObject cycleStartLoanWarningModal;
    private TextMeshProUGUI cycleStartLoanWarningText;

    private GameObject therapistModal;
    private Image therapistBgImage;
    private TextMeshProUGUI therapistBodyText;

    private GameObject lowFundsBanner;
    private Image lowFundsBgImage;

    private GameObject decadeTransitionModal;
    private Image decadeTransitionBgImage;
    private TextMeshProUGUI decadeTransitionText;

    private GameObject retirementModal;
    private Image retirementBgImage;
    private TextMeshProUGUI retirementScoreText;

    private GameObject gameOverModal;
    private TextMeshProUGUI gameOverReasonText;

    // Sound cooldowns
    private float nextHeartbeatTime = 0f;
    private float nextUrgentTickTime = 0f;

    // =========================================================================
    // INITIALIZATION & LIFECYCLE
    // =========================================================================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        if (instance == null)
        {
            var existing = FindObjectOfType<MoneyManager>();
            if (existing != null)
            {
                instance = existing;
                DontDestroyOnLoad(existing.gameObject);
            }
            else
            {
                GameObject go = new GameObject("[MoneyManager]");
                instance = go.AddComponent<MoneyManager>();
                DontDestroyOnLoad(go);
            }
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeAudio();
        ResetLifeStats();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        BuildPersistentUI();
        SetHomeCanvasVisible(false);

        string activeScene = SceneManager.GetActiveScene().name;
        if (IsExcludedScene(activeScene))
        {
            if (hudContainer != null) hudContainer.SetActive(false);
            CloseAllModals();
        }
        else
        {
            RefreshSceneMoneyUI();
        }
    }

    private void Update()
    {
        if (isGameOver || isRestarting) return;

        string activeScene = SceneManager.GetActiveScene().name;
        if (IsExcludedScene(activeScene))
        {
            if (hudContainer != null && hudContainer.activeSelf)
                hudContainer.SetActive(false);
            return;
        }

        if (hasRetired)
        {
            if (hudContainer != null && hudContainer.activeSelf)
                hudContainer.SetActive(false);
            if (jobPromptBanner != null && jobPromptBanner.activeSelf)
                jobPromptBanner.SetActive(false);
            if (persistentHUDCanvas != null && persistentHUDCanvas.gameObject.activeSelf)
                persistentHUDCanvas.gameObject.SetActive(false);
            return;
        }

        if (hudContainer != null && !hudContainer.activeSelf)
            hudContainer.SetActive(true);

        if (IsIntroScene(activeScene))
        {
            if (timerTransform != null && timerTransform.gameObject.activeSelf)
                timerTransform.gameObject.SetActive(false);
            return;
        }
        else
        {
            if (timerTransform != null && !timerTransform.gameObject.activeSelf)
                timerTransform.gameObject.SetActive(true);
        }

        if (!isDecadeRunning) return;

        // 1. Decade Countdown Timer
        decadeTimer -= Time.deltaTime;

        // 2. Passive Spirit Drain
        if (passiveSpiritDrainPerSecond > 0f && currentSpirit > 0f)
        {
            currentSpirit = Mathf.Max(0f, currentSpirit - (passiveSpiritDrainPerSecond * Time.deltaTime));
            OnSpiritChanged?.Invoke(currentSpirit);
        }

        // 3. Mental Health Threshold (< 20) Check
        if (currentSpirit < thresholdSpirit && !isTherapistModalOpen && !isGameOver)
        {
            CheckSpiritAndTherapistCondition();
        }

        // 4. Low Funds Threshold (< 50 AU) Check
        if (currentMoney >= thresholdMoney)
        {
            hasDismissedLowFundsThisThreshold = false;
            if (isLowFundsAlertOpen)
            {
                isLowFundsAlertOpen = false;
                hasDismissedLowFundsThisThreshold = false;
                if (lowFundsBanner != null) lowFundsBanner.SetActive(false);
            }
        }
        else if (currentMoney < thresholdMoney && !isLowFundsAlertOpen && !hasDismissedLowFundsThisThreshold && !isTherapistModalOpen)
        {
            TriggerLowFundsAlert();
        }

        // 5. Job Clock-In Prompt
        UpdateJobClockInLogic();

        // 6. Loan Notification & Dismissal Timer Logic
        UpdateLoanNotificationLogic();

        // 7. UI Update & Tension Jitters
        UpdateHUDVisuals();

        // 8. Decade Completion
        if (decadeTimer <= 0f)
        {
            EndCurrentDecade();
        }
    }

    public void ResetLifeStats()
    {
        isGameOver = false;
        Time.timeScale = 1f;
        currentMoney = startingMoney;
        currentSpirit = startingSpirit;
        currentAge = startingAge;
        currentCreditScore = startingCreditScore;
        currentDecadeIndex = 0;
        decadeTimer = cycleDurationSeconds;
        isDecadeRunning = true;
        hasClockedInThisDecade = false;
        isLateForJob = false;
        isTherapistModalOpen = false;
        isLowFundsAlertOpen = false;
        hasDismissedLowFundsThisThreshold = false;

        // Reset Loan State
        hasActiveLoan = false;
        activeLoanPrincipal = 0f;
        activeLoanTotalAmount = 0f;
        activeLoanRemainingBalance = 0f;
        loanTotalCycles = 0;
        loanCyclesRemaining = 0;
        currentInstallmentAmount = 0f;
        hasPaidInstallmentThisCycle = false;
        isPermanentlyBarredFromLoans = (currentCreditScore < 50);
        loanOriginatedDecadeIndex = -1;
        hasUnpaidLoanAfterRetirement = false;

        isLoanNotificationDismissed = false;
        loanDismissTimer = 0f;
        isLoanReminderOnRight = false;
        loanRightReminderTimer = 0f;

        // Reset Bank History
        savedFdHistory.Clear();
        savedLoanHistory.Clear();
        savedEmergencyHistory.Clear();
        savedActiveFdAmount = 0f;
        savedActiveEmergencyAmount = 0f;
        hasSavedBankData = false;

        activeInvestments.Clear();
        totalLifetimeEarnings = 0f;
        totalWorkEarnings = 0f;
        totalInvestmentPayouts = 0f;
        completedJobShifts = 0;
        onTimeClockIns = 0;
        lateClockIns = 0;
        therapistVisits = 0;
        hasRetired = false;
        SetHomeCanvasVisible(false);
        if (persistentHUDCanvas != null)
            persistentHUDCanvas.gameObject.SetActive(true);
        if (hudContainer != null && !IsExcludedScene(SceneManager.GetActiveScene().name))
            hudContainer.SetActive(true);

        OnMoneyChanged?.Invoke(currentMoney);
        OnSpiritChanged?.Invoke(currentSpirit);
        OnAgeChanged?.Invoke(currentAge);
        OnDecadeChanged?.Invoke(currentDecadeIndex);
        OnCreditScoreChanged?.Invoke(currentCreditScore);
        OnLoanStateUpdated?.Invoke();

        CloseAllModals();
        RefreshSceneMoneyUI();
    }

    // =========================================================================
    // ECONOMY & SPIRIT API
    // =========================================================================

    public void AddMoney(float amount)
    {
        if (amount <= 0f) return;

        currentMoney += amount;
        totalLifetimeEarnings += amount;
        totalWorkEarnings += amount;

        PlayProceduralSound(SoundType.CashDing);
        Debug.Log($"[MoneyManager] Earned +{FormatMoney(amount)}. Balance: {FormatMoney(currentMoney)}");

        OnMoneyChanged?.Invoke(currentMoney);
        RefreshSceneMoneyUI();
    }

    public bool TrySpendMoney(float amount)
    {
        if (amount <= 0f) return true;

        if (currentMoney >= amount)
        {
            currentMoney -= amount;
            PlayProceduralSound(SoundType.Click);
            Debug.Log($"[MoneyManager] Spent -{FormatMoney(amount)}. Balance: {FormatMoney(currentMoney)}");

            OnMoneyChanged?.Invoke(currentMoney);
            RefreshSceneMoneyUI();
            return true;
        }

        PlayProceduralSound(SoundType.ErrorBuzzer);
        Debug.LogWarning($"[MoneyManager] Insufficient funds! Needed {FormatMoney(amount)}, but only have {FormatMoney(currentMoney)}.");
        return false;
    }

    public void SpendMoney(float amount)
    {
        TrySpendMoney(amount);
    }

    public bool HasEnoughMoney(float amount) => currentMoney >= amount;

    public void SetMoney(float amount)
    {
        currentMoney = Mathf.Max(0f, amount);
        OnMoneyChanged?.Invoke(currentMoney);
        RefreshSceneMoneyUI();
    }

    [Header("Spirit Costs Per Decade")]
    [SerializeField] private float[] decadeJobSpiritCosts = new float[] { 50f, 75f, 100f, 125f };

    public void AddSpirit(float amount)
    {
        if (amount <= 0f) return;
        currentSpirit = Mathf.Max(0f, currentSpirit + amount);
        PlayProceduralSound(SoundType.Chime);
        OnSpiritChanged?.Invoke(currentSpirit);
        RefreshSceneMoneyUI();
    }

    public void DrainSpirit(float amount)
    {
        if (amount <= 0f) return;
        currentSpirit = Mathf.Max(0f, currentSpirit - amount);
        OnSpiritChanged?.Invoke(currentSpirit);
        RefreshSceneMoneyUI();

        if (currentSpirit < thresholdSpirit && !isGameOver)
        {
            CheckSpiritAndTherapistCondition();
        }
    }

    public void DrainSpiritForJob()
    {
        int idx = Mathf.Clamp(currentDecadeIndex, 0, decadeJobSpiritCosts.Length - 1);
        float cost = decadeJobSpiritCosts[idx];
        DrainSpirit(cost);
    }

    public void AddSpiritFromGame(int score)
    {
        if (score <= 0) return;
        AddSpirit(score * 1f);
    }

    public void RecordJobPlay() => DrainSpiritForJob();
    public void AddSpiritForGamePoints(int points) => AddSpiritFromGame(points);

    public void CheckSpiritAndTherapistCondition()
    {
        if (isGameOver) return;

        if (currentSpirit < thresholdSpirit)
        {
            if (currentMoney < therapistCost)
            {
                TriggerGameOverModal($"Spirit dropped to {currentSpirit:F0}% (below critical 20%) and you only have {FormatMoney(currentMoney)} (need {FormatMoney(therapistCost)} for therapist).");
            }
            else
            {
                TriggerTherapistModal();
            }
        }
    }

    public float GetCurrentDecadeSalary()
    {
        int index = Mathf.Clamp(currentDecadeIndex, 0, decadeSalaries.Length - 1);
        return decadeSalaries[index];
    }

    public float GetLateJobPenalty()
    {
        int index = Mathf.Clamp(currentDecadeIndex, 0, decadeLatePenalties.Length - 1);
        return decadeLatePenalties[index];
    }

    public float GetCurrentGameCost()
    {
        int index = Mathf.Clamp(currentDecadeIndex, 0, decadeGameCosts.Length - 1);
        return decadeGameCosts[index];
    }

    public string FormatMoney(float amount)
    {
        return $"{currencySymbol}{amount:N0}";
    }

    // =========================================================================
    // LOAN MANAGEMENT API & SYSTEM LOGIC
    // =========================================================================

    /// <summary>
    /// Registers a new loan from BankManager with 10, 20, or 30 year repayment tenure.
    /// Maps tenure to cycles: 10 yrs = 1 cycle, 20 yrs = 2 cycles, 30 yrs = 3 cycles.
    /// Repayment starts from the NEXT decade (current decade is a grace period).
    /// </summary>
    public bool RegisterLoan(float principalAmount, int tenureYears, float totalRepaymentAmount)
    {
        if (IsPermanentlyBarredFromLoans)
        {
            Debug.LogWarning("[MoneyManager] Player is permanently barred from loans due to credit score < 50!");
            return false;
        }

        if (hasActiveLoan)
        {
            Debug.LogWarning("[MoneyManager] Cannot take a new loan while another loan is active!");
            return false;
        }

        hasActiveLoan = true;
        activeLoanPrincipal = principalAmount;
        activeLoanTotalAmount = totalRepaymentAmount;
        activeLoanRemainingBalance = totalRepaymentAmount;
        loanOriginatedDecadeIndex = currentDecadeIndex;
        hasUnpaidLoanAfterRetirement = false;

        // Map tenure years to cycles: 10 yrs -> 1 cycle, 20 yrs -> 2 cycles, 30 yrs -> 3 cycles
        if (tenureYears <= 10) loanTotalCycles = 1;
        else if (tenureYears <= 20) loanTotalCycles = 2;
        else loanTotalCycles = 3;

        loanCyclesRemaining = loanTotalCycles;
        currentInstallmentAmount = totalRepaymentAmount / loanTotalCycles;
        hasPaidInstallmentThisCycle = false;

        // Reset notification timers (will only activate once next decade begins)
        isLoanNotificationDismissed = false;
        loanDismissTimer = 0f;
        isLoanReminderOnRight = false;
        loanRightReminderTimer = 0f;
        HideLoanBanners();

        OnLoanStateUpdated?.Invoke();
        Debug.Log($"[MoneyManager] Registered Loan in Decade {currentDecadeIndex}: Principal {FormatMoney(principalAmount)}, Total Repay {FormatMoney(totalRepaymentAmount)}, Tenure {tenureYears} yrs ({loanTotalCycles} cycles). Installment per cycle: {FormatMoney(currentInstallmentAmount)}. Repayment starts next decade!");
        return true;
    }

    public void ModifyCreditScore(int amount, string reason = "")
    {
        currentCreditScore = Mathf.Clamp(currentCreditScore + amount, 0, 900);

        if (currentCreditScore < 50 && !isPermanentlyBarredFromLoans)
        {
            isPermanentlyBarredFromLoans = true;
            Debug.LogWarning("[MoneyManager] Credit score dropped below 50! Permanently barred from taking future loans.");
        }

        OnCreditScoreChanged?.Invoke(currentCreditScore);
        OnLoanStateUpdated?.Invoke();
        Debug.Log($"[MoneyManager] Credit Score changed by {amount} ({reason}). Current Score: {currentCreditScore}");
    }

    /// <summary>
    /// Called when the player clicks "Pay" on the loan repayment banner.
    /// Repayment is only collected starting from the next decade after the loan was taken.
    /// </summary>
    public void PayLoanInstallment()
    {
        if (!hasActiveLoan || hasPaidInstallmentThisCycle || IsInLoanGraceDecade) return;

        // For a 10-year loan (1 cycle), ensure full remaining balance is collected in that next decade
        float amountDue = (loanTotalCycles == 1) ? activeLoanRemainingBalance : currentInstallmentAmount;

        if (currentMoney >= amountDue)
        {
            float paidAmount = amountDue;
            currentMoney -= paidAmount;
            activeLoanRemainingBalance = Mathf.Max(0f, activeLoanRemainingBalance - paidAmount);
            loanCyclesRemaining = Mathf.Max(0, loanCyclesRemaining - 1);
            hasPaidInstallmentThisCycle = true;

            // Reward credit score for on-time payment
            ModifyCreditScore(15, "On-time loan installment payment");

            PlayProceduralSound(SoundType.CashDing);

            int tenureYears = loanTotalCycles * 10;
            bool isFullyPaid = (loanCyclesRemaining <= 0 || activeLoanRemainingBalance <= 0.01f);

            if (isFullyPaid)
            {
                hasActiveLoan = false;
                activeLoanPrincipal = 0f;
                activeLoanRemainingBalance = 0f;
                loanOriginatedDecadeIndex = -1;
                Debug.Log("[MoneyManager] Loan fully repaid! Active loan cleared.");

                // Update existing active loan record in history & log completion
                UpdateActiveLoanRecordStatus("PAID OFF", "0 cycles left | Credit +15");
                AppendLoanHistoryRecord(new BankRecord(
                    1,
                    paidAmount,
                    tenureYears,
                    10f,
                    0f,
                    "FINAL PAYMENT",
                    $"Loan Cleared | Credit +15 ({currentCreditScore})",
                    $"Age {currentAge}"
                ));
            }
            else
            {
                Debug.Log($"[MoneyManager] Loan installment of {FormatMoney(paidAmount)} paid! Remaining balance: {FormatMoney(activeLoanRemainingBalance)}, Cycles left: {loanCyclesRemaining}");

                UpdateActiveLoanRecordStatus("ACTIVE", $"{loanCyclesRemaining}/{loanTotalCycles} cycles left");
                AppendLoanHistoryRecord(new BankRecord(
                    1,
                    paidAmount,
                    tenureYears,
                    10f,
                    activeLoanRemainingBalance,
                    "INSTALLMENT PAID",
                    $"{loanCyclesRemaining} cycle(s) left | Credit +15 ({currentCreditScore})",
                    $"Age {currentAge}"
                ));
            }

            OnMoneyChanged?.Invoke(currentMoney);
            OnLoanStateUpdated?.Invoke();
            HideLoanBanners();
            RefreshSceneMoneyUI();
        }
        else
        {
            PlayProceduralSound(SoundType.ErrorBuzzer);
            Debug.LogWarning($"[MoneyManager] Insufficient funds to pay loan installment! Need {FormatMoney(amountDue)}, have {FormatMoney(currentMoney)}.");
        }
    }

    /// <summary>
    /// Called when the player clicks "Dismiss" on the loan repayment banner.
    /// Decreases credit score by 20 points and schedules reminder on the right in 30 seconds for 10 seconds.
    /// </summary>
    public void DismissLoanInstallment()
    {
        if (!hasActiveLoan || hasPaidInstallmentThisCycle || IsInLoanGraceDecade) return;

        // Penalty: -20 credit score for dismissing reminder
        ModifyCreditScore(-20, "Dismissed loan payment reminder");

        PlayProceduralSound(SoundType.Click);
        Debug.LogWarning("[MoneyManager] Loan installment reminder dismissed! Credit score decreased by 20 points.");

        int tenureYears = loanTotalCycles * 10;
        float amountDue = (loanTotalCycles == 1) ? activeLoanRemainingBalance : currentInstallmentAmount;
        AppendLoanHistoryRecord(new BankRecord(
            1,
            amountDue,
            tenureYears,
            10f,
            activeLoanRemainingBalance,
            "DISMISSED (-20 CR)",
            $"Credit Score: {currentCreditScore}" + (IsPermanentlyBarredFromLoans ? " [BARRED]" : ""),
            $"Age {currentAge}"
        ));

        // Hide both banners and start 30-second countdown to show on the right side for 10 seconds
        HideLoanBanners();
        isLoanNotificationDismissed = true;
        loanDismissTimer = 0f;
        isLoanReminderOnRight = false;
        loanRightReminderTimer = 0f;
    }

    private void UpdateActiveLoanRecordStatus(string newStatus, string newDetails)
    {
        for (int i = 0; i < savedLoanHistory.Count; i++)
        {
            if (savedLoanHistory[i].status == "ACTIVE" || savedLoanHistory[i].status == "DISBURSED")
            {
                savedLoanHistory[i].status = newStatus;
                savedLoanHistory[i].details = newDetails;
                break;
            }
        }
    }

    private void UpdateLoanNotificationLogic()
    {
        // Repayment only starts from the NEXT decade after taking the loan
        if (!hasActiveLoan || hasPaidInstallmentThisCycle || isGameOver || IsInLoanGraceDecade)
        {
            HideLoanBanners();
            return;
        }

        float amountDue = (loanTotalCycles == 1) ? activeLoanRemainingBalance : currentInstallmentAmount;
        string termLabel = (loanTotalCycles == 1)
            ? "Full 10-Yr Loan Due This Cycle"
            : $"Cycle Installment ({loanCyclesRemaining}/{loanTotalCycles} left)";

        // State 1: Initial / Active prompt on the LEFT side of the screen
        if (!isLoanNotificationDismissed && !isLoanReminderOnRight)
        {
            if (loanBannerLeft != null && !loanBannerLeft.activeSelf)
            {
                loanBannerLeft.SetActive(true);
            }
            if (loanBannerLeftText != null)
            {
                loanBannerLeftText.text = $"<color=#FF8A80><b>Pay for loan - {FormatMoney(amountDue)}</b></color>\n" +
                                          $"<size=85%><color=#CFD8DC>{termLabel}</color></size>";
            }
        }
        // State 2: Dismissed -> Waiting 30 seconds before reappearing on the RIGHT side
        else if (isLoanNotificationDismissed)
        {
            loanDismissTimer += Time.deltaTime;
            if (loanDismissTimer >= 30f)
            {
                isLoanNotificationDismissed = false;
                isLoanReminderOnRight = true;
                loanRightReminderTimer = 0f;

                if (loanBannerLeft != null) loanBannerLeft.SetActive(false);
                if (loanBannerRight != null)
                {
                    loanBannerRight.SetActive(true);
                    if (loanBannerRightText != null)
                    {
                        loanBannerRightText.text = $"<color=#FF8A80><b>Pay for loan - {FormatMoney(amountDue)}</b></color>\n" +
                                                   $"<size=85%><color=#FFE082> Due this cycle ({loanCyclesRemaining} left)</color></size>";
                    }
                }
            }
        }
        // State 3: Reappeared on the RIGHT side for 10 seconds
        else if (isLoanReminderOnRight)
        {
            loanRightReminderTimer += Time.deltaTime;
            if (loanRightReminderTimer >= 10f)
            {
                isLoanReminderOnRight = false;
                if (loanBannerRight != null) loanBannerRight.SetActive(false);

                // Resume 30-second dismiss cooldown cycle while installment remains unpaid
                loanDismissTimer = 0f;
                isLoanNotificationDismissed = true;
            }
        }
    }

    private void HideLoanBanners()
    {
        if (loanBannerLeft != null) loanBannerLeft.SetActive(false);
        if (loanBannerRight != null) loanBannerRight.SetActive(false);
    }

    // =========================================================================
    // JOB CLOCK-IN & SALARY LOGIC
    // =========================================================================

    private void UpdateJobClockInLogic()
    {
        if (hasClockedInThisDecade)
        {
            if (jobPromptBanner != null && jobPromptBanner.activeSelf)
                jobPromptBanner.SetActive(false);
            return;
        }

        // If player is already in JobMe scene, auto-record clock-in on-time and suppress banner/penalty
        string activeScene = SceneManager.GetActiveScene().name;
        if (IsJobScene(activeScene))
        {
            hasClockedInThisDecade = true;
            isLateForJob = false;
            onTimeClockIns++;
            if (jobPromptBanner != null && jobPromptBanner.activeSelf)
                jobPromptBanner.SetActive(false);
            return;
        }

        float timePassedThisDecade = cycleDurationSeconds - decadeTimer;

        if (timePassedThisDecade <= firstMinuteJobWindowSeconds)
        {
            float secondsLeftToClockIn = firstMinuteJobWindowSeconds - timePassedThisDecade;

            if (jobPromptBanner != null)
            {
                jobPromptBanner.SetActive(true);
                if (jobPromptText != null)
                {
                    jobPromptText.text = $"<color=#FFD54F><b> CLOCK IN TO WORK!</b></color>\n" +
                                         $"Time Remaining: <color=#FF1744><b>{Mathf.CeilToInt(secondsLeftToClockIn)}s</b></color>  |  " +
                                         $"Full Pay: <b>{FormatMoney(GetCurrentDecadeSalary())}</b>";
                }
            }

            if (secondsLeftToClockIn <= 10f && Time.time >= nextUrgentTickTime)
            {
                nextUrgentTickTime = Time.time + 1f;
                PlayProceduralSound(SoundType.Tick);
            }
        }
        else
        {
            if (!isLateForJob)
            {
                isLateForJob = true;
                lateClockIns++;
                PlayProceduralSound(SoundType.ErrorBuzzer);
            }

            if (jobPromptBanner != null)
            {
                jobPromptBanner.SetActive(true);
                if (jobPromptText != null)
                {
                    jobPromptText.text = $"<color=#FF5252><b> LATE CLOCK-IN FOR JOB!</b></color>\n" +
                                         $"Penalty: <b>-{FormatMoney(GetLateJobPenalty())}</b> docked from wage.";
                }
            }
        }
    }

    public void RecordJobClockIn()
    {
        if (hasClockedInThisDecade) return;
        hasClockedInThisDecade = true;
        float timePassed = cycleDurationSeconds - decadeTimer;

        string activeScene = SceneManager.GetActiveScene().name;
        if (IsJobScene(activeScene) || timePassed <= firstMinuteJobWindowSeconds)
        {
            isLateForJob = false;
            onTimeClockIns++;
            PlayProceduralSound(SoundType.Chime);
        }
        else
        {
            isLateForJob = true;
        }

        if (jobPromptBanner != null) jobPromptBanner.SetActive(false);
    }

    public void RecordJobCompleted() => completedJobShifts++;

    public void RegisterInvestment(float principal, int tenureYears, float annualRate, float maturityValue)
    {
        InvestmentRecord record = new InvestmentRecord
        {
            principal = principal,
            tenureYears = tenureYears,
            annualRate = annualRate,
            maturityValue = maturityValue,
            startAge = currentAge,
            matureAge = currentAge + tenureYears,
            hasMatured = false
        };
        activeInvestments.Add(record);
    }

    // =========================================================================
    // DECADE TRANSITION & RETIREMENT
    // =========================================================================

    private void EndCurrentDecade()
    {
        isDecadeRunning = false;
        decadeTimer = 0f;

        // 1. Check Loan Default Condition FIRST (only applies if NOT in the grace decade where the loan was taken):
        // - If 10-year loan (1 cycle), they must pay the full loan in the next decade itself, else Game Over.
        // - If 20-year or 30-year loan, they must pay that decade's installment, else Game Over.
        if (hasActiveLoan && !IsInLoanGraceDecade && !hasPaidInstallmentThisCycle)
        {
            UpdateActiveLoanRecordStatus("DEFAULTED", "Failed to pay cycle installment");
            string failReason = (loanTotalCycles == 1)
                ? "Game Over: You failed to repay your 10-year loan in the following decade."
                : "Game Over: You failed to pay your loan installment this decade.";
            TriggerGameOverModal(failReason);
            return;
        }

        // 2. Check Low Money / Low Spirit Failure Conditions
        if (currentMoney < thresholdMoney)
        {
            TriggerGameOverModal($"Decade ended with only {FormatMoney(currentMoney)} (below minimum required {FormatMoney(thresholdMoney)} AU). Game Over!");
            return;
        }

        if (currentSpirit < thresholdSpirit)
        {
            TriggerGameOverModal($"Decade ended with Spirit at {currentSpirit:F0}% (below minimum {thresholdSpirit}%). Game Over!");
            return;
        }

        int previousAge = currentAge;
        currentAge += yearsPerDecade;
        currentDecadeIndex++;

        OnAgeChanged?.Invoke(currentAge);
        OnDecadeChanged?.Invoke(currentDecadeIndex);

        // Reset installment flag for the upcoming cycle
        hasPaidInstallmentThisCycle = false;
        isLoanNotificationDismissed = false;
        loanDismissTimer = 0f;
        isLoanReminderOnRight = false;
        loanRightReminderTimer = 0f;

        // Check matured investments
        float totalMaturedPayout = 0f;
        int maturedCount = 0;
        for (int i = 0; i < activeInvestments.Count; i++)
        {
            var inv = activeInvestments[i];
            if (!inv.hasMatured && currentAge >= inv.matureAge)
            {
                inv.hasMatured = true;
                totalMaturedPayout += inv.maturityValue;
                maturedCount++;

                // Update matching record in savedFdHistory to MATURED
                for (int j = 0; j < savedFdHistory.Count; j++)
                {
                    var r = savedFdHistory[j];
                    if (r.status == "ACTIVE" && Mathf.Approximately(r.amount, inv.principal) && r.durationYears == inv.tenureYears)
                    {
                        r.status = "MATURED";
                        r.details = $"Matured at Age {inv.matureAge} (+{FormatMoney(inv.maturityValue - inv.principal)})";
                        break;
                    }
                }
            }
        }

        // Recalculate remaining active FD amount
        float remainingActiveFd = 0f;
        for (int j = 0; j < savedFdHistory.Count; j++)
        {
            if (savedFdHistory[j].status == "ACTIVE")
            {
                remainingActiveFd += savedFdHistory[j].amount;
            }
        }
        savedActiveFdAmount = remainingActiveFd;

        if (totalMaturedPayout > 0f)
        {
            currentMoney += totalMaturedPayout;
            totalInvestmentPayouts += totalMaturedPayout;
            OnMoneyChanged?.Invoke(currentMoney);
        }

        PlayProceduralSound(SoundType.DecadeFanfare);

        if (currentDecadeIndex >= totalDecades)
        {
            // Handle any remaining loan upon reaching retirement:
            // If they have money to settle the remaining balance in one go, deduct it;
            // otherwise flag hasUnpaidLoanAfterRetirement = true for the UI to display.
            if (hasActiveLoan && activeLoanRemainingBalance > 0f)
            {
                if (currentMoney >= activeLoanRemainingBalance)
                {
                    float settlementAmount = activeLoanRemainingBalance;
                    currentMoney -= settlementAmount;
                    int tenureYears = loanTotalCycles * 10;

                    hasActiveLoan = false;
                    activeLoanPrincipal = 0f;
                    activeLoanRemainingBalance = 0f;
                    loanCyclesRemaining = 0;
                    loanOriginatedDecadeIndex = -1;
                    hasUnpaidLoanAfterRetirement = false;

                    UpdateActiveLoanRecordStatus("SETTLED AT RETIREMENT", "Paid in full at retirement");
                    AppendLoanHistoryRecord(new BankRecord(
                        1,
                        settlementAmount,
                        tenureYears,
                        10f,
                        0f,
                        "RETIREMENT SETTLEMENT",
                        "Settled remaining balance in one go",
                        $"Age {currentAge}"
                    ));

                    OnMoneyChanged?.Invoke(currentMoney);
                    OnLoanStateUpdated?.Invoke();
                    RefreshSceneMoneyUI();
                    Debug.Log($"[MoneyManager] Remaining loan of {FormatMoney(settlementAmount)} settled in one go at retirement.");
                }
                else
                {
                    hasUnpaidLoanAfterRetirement = true;
                    UpdateActiveLoanRecordStatus("UNPAID AT RETIREMENT", $"Remaining: {FormatMoney(activeLoanRemainingBalance)}");
                    OnLoanStateUpdated?.Invoke();
                    Debug.LogWarning($"[MoneyManager] Insufficient funds to settle remaining loan ({FormatMoney(activeLoanRemainingBalance)}) at retirement. Flagged hasUnpaidLoanAfterRetirement = true.");
                }
            }

            TriggerRetirementScreen();
        }
        else
        {
            ShowDecadeTransitionScreen(previousAge, currentAge, totalMaturedPayout, maturedCount);
        }
    }

    public void BeginNextDecade()
    {
        CloseAllModals();

        decadeTimer = cycleDurationSeconds;
        isDecadeRunning = true;
        hasClockedInThisDecade = false;
        isLateForJob = false;
        hasPaidInstallmentThisCycle = false;

        // Reset loan notification timers so left prompt shows fresh for the new cycle
        isLoanNotificationDismissed = false;
        loanDismissTimer = 0f;
        isLoanReminderOnRight = false;
        loanRightReminderTimer = 0f;

        // If player is already in JobMe scene at the start of the decade, auto clock-in without penalty
        string activeScene = SceneManager.GetActiveScene().name;
        if (IsJobScene(activeScene))
        {
            hasClockedInThisDecade = true;
            isLateForJob = false;
            onTimeClockIns++;
            if (jobPromptBanner != null) jobPromptBanner.SetActive(false);
            Debug.Log($"[MoneyManager] Decade {currentDecadeIndex} started while already in Job scene ({activeScene}). Clocked in automatically with zero penalty.");
        }

        // At the very beginning of each cycle where repayment is active (not the grace decade),
        // display a warning notification if an active loan exists.
        if (hasActiveLoan && !IsInLoanGraceDecade)
        {
            ShowCycleStartLoanWarning();
        }

        OnLoanStateUpdated?.Invoke();
        RefreshSceneMoneyUI();
    }

    private void ShowCycleStartLoanWarning()
    {
        if (cycleStartLoanWarningModal != null)
        {
            cycleStartLoanWarningModal.SetActive(true);
            if (cycleStartLoanWarningText != null)
            {
                float amountDue = (loanTotalCycles == 1) ? activeLoanRemainingBalance : currentInstallmentAmount;
                string termNote = (loanTotalCycles == 1)
                    ? "Your 10-year loan must be repaid in full during this decade."
                    : $"Installment due this cycle: <color=#FFE082><b>{FormatMoney(amountDue)}</b></color>";

                cycleStartLoanWarningText.text =
                    $"<color=#FF5252><b> CYCLE START WARNING: ACTIVE LOAN</b></color>\n\n" +
                    $"Your loan repayment starts this decade!\n" +
                    $"{termNote}\n" +
                    $"Remaining balance: <color=#FF8A80><b>{FormatMoney(activeLoanRemainingBalance)}</b></color> ({loanCyclesRemaining} cycle(s) left)\n\n" +
                    $"Failure to pay before the cycle ends will result in <b>Game Over</b>.";
            }
        }
    }

    public void DismissCycleStartLoanWarning()
    {
        if (cycleStartLoanWarningModal != null) cycleStartLoanWarningModal.SetActive(false);
    }

    private void ShowDecadeTransitionScreen(int fromAge, int toAge, float maturedPayout, int maturedCount)
    {
        if (decadeTransitionModal == null) return;
        decadeTransitionModal.SetActive(true);

        if (decadeTransitionBgImage != null && customDecadeTransitionSprite != null)
            decadeTransitionBgImage.sprite = customDecadeTransitionSprite;

        string payoutLine = maturedCount > 0
            ? $"<color=#69F0AE><b> Investment Return:</b> {FormatMoney(maturedPayout)} from {maturedCount} matured Fixed Deposit(s)!</color>\n"
            : $"<color=#B0BEC5><i>No investments matured this decade.</i></color>\n";

        float nextSalary = GetCurrentDecadeSalary();
        float nextGameCost = GetCurrentGameCost();

        if (decadeTransitionText != null)
        {
            decadeTransitionText.text =
                $"<size=140%><b>10 YEARS HAVE PASSED...</b></size>\n" +
                $"<color=#FFE082>You have aged from <b>{fromAge}</b> to <b>{toAge} Years Old</b>.</color>\n\n" +
                $"{payoutLine}\n" +
                $"<size=115%><b> Career & Economy Update:</b></size>\n" +
                $"• Promoted Base Salary: <color=#69F0AE><b>{FormatMoney(nextSalary)}</b></color>\n" +
                $"• Market Inflation (Games): <color=#FF8A80><b>{FormatMoney(nextGameCost)}</b></color>\n" +
                $"• Credit Score: <color=#80D8FF><b>{currentCreditScore}</b></color>\n" +
                $"• Active Loan Balance: <color=#FF8A80><b>{(hasActiveLoan ? FormatMoney(activeLoanRemainingBalance) : "None")}</b></color>\n" +
                $"• Active Bank Balance: <color=#A7FFEB><b>{FormatMoney(currentMoney)}</b></color>";
        }
    }

    private void TriggerRetirementScreen()
    {
        hasRetired = true;
        CloseAllModals();
        if (hudContainer != null) hudContainer.SetActive(false);
        UpdateHomeRetirementUI();
    }

    public void UpdateHomeRetirementUI()
    {
        if (!hasRetired) return;

        float wealthScore = currentMoney * 2.0f;
        float spiritScore = currentSpirit * 25.0f;
        float investmentScore = totalInvestmentPayouts * 1.5f;
        float careerScore = (onTimeClockIns * 150f) - (lateClockIns * 80f) + (completedJobShifts * 100f);
        float finalLifeScore = Mathf.Max(0f, wealthScore + spiritScore + investmentScore + careerScore);

        string endingName = DetermineRetirementEnding(finalLifeScore, out string endingTitle, out string endingRemark);

        // Enable and populate the scene's 'Home' Canvas
        ResolveHomeRetirementUI();
        if (homeRetirementCanvas != null)
        {
            homeRetirementCanvas.SetActive(true);

            if (homePanelImage != null)
            {
                Sprite loadedSprite = LoadEndingSpriteByName(endingName);
                if (loadedSprite != null)
                {
                    homePanelImage.sprite = loadedSprite;
                }
            }

            if (homeScoreText != null)
            {
                homeScoreText.text = $"{finalLifeScore:N0}";
            }

            if (homeRemarksText != null)
            {
                string loanStatusLine = hasUnpaidLoanAfterRetirement
                    ? $"\nUnpaid Loan: {FormatMoney(activeLoanRemainingBalance)}"
                    : "";

                homeRemarksText.text =
                    $"<b>{endingTitle}</b>\n" +
                    $"{endingRemark}\n\n" +
                    $"Wealth: {FormatMoney(currentMoney)} | Spirit: {currentSpirit:F0}%\n" +
                    $"Work Earned: {FormatMoney(totalWorkEarnings)} | FD Earned: {FormatMoney(totalInvestmentPayouts)}\n" +
                    $"Credit Score: {currentCreditScore}" +
                    loanStatusLine;
            }

            // Hide fallback procedural modal since the scene's Home Canvas is displayed
            if (retirementModal != null) retirementModal.SetActive(false);
            if (persistentHUDCanvas != null) persistentHUDCanvas.gameObject.SetActive(false);
            return;
        }

        // Fallback procedural modal if 'Home' Canvas is not present in the active scene (e.g. inside a minigame)
        if (persistentHUDCanvas != null) persistentHUDCanvas.gameObject.SetActive(true);
        if (retirementModal == null) return;
        retirementModal.SetActive(true);

        if (retirementBgImage != null && customRetirementSprite != null)
            retirementBgImage.sprite = customRetirementSprite;

        string fallbackLoanLine = "";
        if (hasUnpaidLoanAfterRetirement)
        {
            fallbackLoanLine = $"\n• Unpaid Post-Retirement Loan: <color=#FF5252><b>{FormatMoney(activeLoanRemainingBalance)} (Unsettled)</b></color>";
        }

        if (retirementScoreText != null)
        {
            retirementScoreText.text =
                $"<size=140%><b> CASPIAN'S RETIREMENT & SETTLEMENT ({endingTitle}) </b></size>\n" +
                $"<size=135%><b>FINAL LIFE SCORE: {finalLifeScore:N0} POINTS</b></size>\n\n" +
                $"• Final Liquid Wealth: <color=#69F0AE><b>{FormatMoney(currentMoney)}</b></color>\n" +
                $"• Final Credit Score: <color=#80D8FF><b>{currentCreditScore}</b></color>\n" +
                $"• Final Mental Spirit: <color=#A7FFEB><b>{currentSpirit:F0}%</b></color>\n" +
                $"• Lifetime Investment Returns: <color=#FFE082><b>{FormatMoney(totalInvestmentPayouts)}</b></color>" +
                fallbackLoanLine;
        }
    }

    private string DetermineRetirementEnding(float finalLifeScore, out string title, out string remark)
    {
        // 1. LoanNotPaid: Retired with an unpaid loan balance
        if (hasUnpaidLoanAfterRetirement)
        {
            title = "The Indebted Retiree";
            remark = "You reached retirement with an unsettled loan hanging over your golden years.";
            return "LoanNotPayed";
        }

        // 2. ZenMaster: Reached top overall value (high wealth, high spirit, and high life score)
        if (currentSpirit >= 90f && currentMoney >= 500f && finalLifeScore >= 3500f)
        {
            title = "The Zen Master";
            remark = "You achieved peak balance—high wealth, peaceful spirit, and maximum life value.";
            return "ZenMaster";
        }

        // 3. FDMaster: Earned the most through Fixed Deposits
        if (totalInvestmentPayouts > 0f && totalInvestmentPayouts >= totalWorkEarnings)
        {
            title = "The FD Master";
            remark = "Your smart Fixed Deposit investments earned you the most wealth.";
            return "FDMaster";
        }

        // 4. Worker: Earned the most through dedicated work shifts
        if (completedJobShifts >= 3 && totalWorkEarnings > totalInvestmentPayouts)
        {
            title = "The Hard Worker";
            remark = "Through steady shifts and hard work, you built your retirement fortune.";
            return "Worker";
        }

        // 5. Classic: Default ending when no special condition is met
        title = "The Classic Retiree";
        remark = "You lived a steady, classic life and reached retirement safely.";
        return "Classic";
    }

    private Sprite LoadEndingSpriteByName(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;

        // 1. Try Resources folder (Resources/EndScreen/<name> or Resources/<name>)
        Sprite resSprite = Resources.Load<Sprite>($"EndScreen/{spriteName}");
        if (resSprite != null) return resSprite;

        resSprite = Resources.Load<Sprite>(spriteName);
        if (resSprite != null) return resSprite;

#if UNITY_EDITOR
        // 2. Editor fallback: load directly from Assets/EndScreen by file name
        string[] guids = UnityEditor.AssetDatabase.FindAssets(spriteName, new[] { "Assets/EndScreen" });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
            if (string.Equals(fileName, spriteName, StringComparison.OrdinalIgnoreCase))
            {
                Sprite editorSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (editorSprite != null) return editorSprite;
            }
        }
#endif
        Debug.LogWarning($"[MoneyManager] Could not find ending sprite named '{spriteName}' in Resources/EndScreen or Assets/EndScreen.");
        return null;
    }

    private void ResolveHomeRetirementUI()
    {
        // Re-find if null, destroyed, or referencing an unloaded scene
        if (homeRetirementCanvas == null || !homeRetirementCanvas.scene.IsValid() || !homeRetirementCanvas.scene.isLoaded)
        {
            homeRetirementCanvas = null;
            homePanelImage = null;
            homeScoreText = null;
            homeRemarksText = null;
            homeRetryButton = null;

            Canvas[] allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
            for (int i = 0; i < allCanvases.Length; i++)
            {
                Canvas c = allCanvases[i];
                if (c != null && c.gameObject.scene.IsValid() && c.gameObject.scene.isLoaded && c.gameObject.name == "Home")
                {
                    homeRetirementCanvas = c.gameObject;
                    break;
                }
            }
        }

        if (homeRetirementCanvas != null)
        {
            if (homePanelImage == null)
            {
                Transform panelTr = homeRetirementCanvas.transform.Find("Panel");
                if (panelTr != null) homePanelImage = panelTr.GetComponent<Image>();
            }

            if (homeScoreText == null)
            {
                Transform scoreTr = homeRetirementCanvas.transform.Find("Score");
                if (scoreTr != null) homeScoreText = scoreTr.GetComponent<TextMeshProUGUI>();
            }

            if (homeRemarksText == null)
            {
                Transform remarksTr = homeRetirementCanvas.transform.Find("Remarks");
                if (remarksTr != null) homeRemarksText = remarksTr.GetComponent<TextMeshProUGUI>();
            }

            if (homeRetryButton == null)
            {
                Transform retryTr = homeRetirementCanvas.transform.Find("Retry")
                                 ?? homeRetirementCanvas.transform.Find("RetryButton")
                                 ?? homeRetirementCanvas.transform.Find("Button");
                if (retryTr != null)
                {
                    homeRetryButton = retryTr.GetComponent<Button>();
                }
                if (homeRetryButton == null)
                {
                    homeRetryButton = homeRetirementCanvas.GetComponentInChildren<Button>(true);
                }
            }

            if (homeRetryButton != null)
            {
                homeRetryButton.onClick.RemoveListener(RestartLifeSimulation);
                homeRetryButton.onClick.AddListener(RestartLifeSimulation);
            }
        }
    }

    /// <summary>
    /// Public hook for the Retry button on the Retirement Canvas (can also be assigned in Inspector OnClick).
    /// </summary>
    public void OnRetryButtonClicked()
    {
        PlayProceduralSound(SoundType.Click);
        RestartLifeSimulation();
    }

    private void SetHomeCanvasVisible(bool visible)
    {
        if (visible)
        {
            UpdateHomeRetirementUI();
        }
        else
        {
            ResolveHomeRetirementUI();
            if (homeRetirementCanvas != null)
            {
                homeRetirementCanvas.SetActive(false);
            }
            if (retirementModal != null)
            {
                retirementModal.SetActive(false);
            }
        }
    }

    public void TriggerTherapistModal()
    {
        isTherapistModalOpen = true;
        if (therapistModal != null)
        {
            therapistModal.SetActive(true);
            if (therapistBgImage != null && customTherapistPopupSprite != null)
                therapistBgImage.sprite = customTherapistPopupSprite;

            if (therapistBodyText != null)
            {
                therapistBodyText.text =
                    $"<color=#FF5252><b> MENTAL HEALTH CRISIS!</b></color>\n\n" +
                    $"Spirit has plummeted to <color=#FF1744><b>{currentSpirit:F0}%</b></color>.\n\n" +
                    $"Consult a licensed therapist for <b>{FormatMoney(therapistCost)}</b> to restore <b>+{therapistRestoreAmount:F0}% Spirit</b>?";
            }
        }
    }

    public void PayTherapist()
    {
        if (currentMoney >= therapistCost)
        {
            currentMoney -= therapistCost;
            currentSpirit = 100f;
            therapistVisits++;
            PlayProceduralSound(SoundType.Chime);
            OnMoneyChanged?.Invoke(currentMoney);
            OnSpiritChanged?.Invoke(currentSpirit);
            isTherapistModalOpen = false;
            if (therapistModal != null) therapistModal.SetActive(false);
            RefreshSceneMoneyUI();
        }
        else
        {
            PlayProceduralSound(SoundType.ErrorBuzzer);
            isTherapistModalOpen = false;
            if (therapistModal != null) therapistModal.SetActive(false);
            TriggerGameOverModal($"Spirit dropped to {currentSpirit:F0}% and you could not afford the therapist.");
        }
    }

    public void DismissTherapist()
    {
        isTherapistModalOpen = false;
        if (therapistModal != null) therapistModal.SetActive(false);
        if (currentSpirit < thresholdSpirit)
        {
            TriggerGameOverModal($"You dismissed the therapist while Spirit was at {currentSpirit:F0}%. Caspian collapsed from burnout!");
        }
    }

    public void TriggerGameOverModal(string reason)
    {
        isGameOver = true;
        isDecadeRunning = false;
        CloseAllModals();

        if (gameOverModal != null)
        {
            gameOverModal.SetActive(true);
            if (gameOverReasonText != null)
            {
                gameOverReasonText.text =
                    $"<size=170%><color=#FF1744><b>" +
                    $" GAME OVER </b></color></size>\n\n" +
                    $"<size=130%><color=#FFE082><b>{reason}</b></color></size>\n\n" +
                    $"<b>Final Status:</b>\n" +
                    $"• Credit Score: <color=#80D8FF><b>{currentCreditScore}</b></color>\n" +
                    $"• Bank Balance: <color=#69F0AE><b>{FormatMoney(currentMoney)}</b></color>\n" +
                    $"• Age: <b>{currentAge} Years Old</b>";
            }
        }

        PlayProceduralSound(SoundType.ErrorBuzzer);
        Time.timeScale = 0f;
    }

    public void RestartLifeSimulation()
    {
        isRestarting = true;
        Time.timeScale = 1f;
        ResetLifeStats();
        SceneManager.LoadScene("worldNew");
    }

    public void TriggerLowFundsAlert()
    {
        isLowFundsAlertOpen = true;
        if (lowFundsBanner != null)
        {
            lowFundsBanner.SetActive(true);
            if (lowFundsBgImage != null && customLowFundsSprite != null)
                lowFundsBgImage.sprite = customLowFundsSprite;
        }
    }

    public void DismissLowFundsAlert()
    {
        isLowFundsAlertOpen = false;
        hasDismissedLowFundsThisThreshold = true;
        if (lowFundsBanner != null) lowFundsBanner.SetActive(false);
    }

    public void OpenBankSceneFromAlert()
    {
        DismissLowFundsAlert();
        SceneManager.LoadScene("Bank");
    }

    private void CloseAllModals()
    {
        if (jobPromptBanner != null) jobPromptBanner.SetActive(false);
        if (loanBannerLeft != null) loanBannerLeft.SetActive(false);
        if (loanBannerRight != null) loanBannerRight.SetActive(false);
        if (cycleStartLoanWarningModal != null) cycleStartLoanWarningModal.SetActive(false);
        if (therapistModal != null) therapistModal.SetActive(false);
        if (lowFundsBanner != null) lowFundsBanner.SetActive(false);
        if (decadeTransitionModal != null) decadeTransitionModal.SetActive(false);
        if (retirementModal != null) retirementModal.SetActive(false);
        if (gameOverModal != null) gameOverModal.SetActive(false);
        if (!hasRetired) SetHomeCanvasVisible(false);

        isTherapistModalOpen = false;
        isLowFundsAlertOpen = false;
        hasDismissedLowFundsThisThreshold = false;
    }

    // =========================================================================
    // UI VISUALS & HUD CONSTRUCTION
    // =========================================================================

    private void UpdateHUDVisuals()
    {
        if (hudAgeText != null)
        {
            string creditColor = currentCreditScore < 50 ? "#FF1744" : "#80D8FF";
            hudAgeText.text = $"AGE: {currentAge}  |  CREDIT: <color={creditColor}><b>{currentCreditScore}</b></color>";
        }

        int minutes = Mathf.FloorToInt(decadeTimer / 60f);
        int seconds = Mathf.FloorToInt(decadeTimer % 60f);
        string timeStr = $"{minutes:D2}:{seconds:D2}";

        if (hudTimerText != null)
        {
            if (decadeTimer <= 30f)
            {
                hudTimerText.text = $"<color=#FF1744><b> {timeStr}</b></color>";
                if (timerTransform != null)
                {
                    float jitterX = UnityEngine.Random.Range(-2.5f, 2.5f);
                    float jitterY = UnityEngine.Random.Range(-2.5f, 2.5f);
                    timerTransform.anchoredPosition = timerBaseAnchoredPos + new Vector2(jitterX, jitterY);
                }
                if (Time.time >= nextHeartbeatTime)
                {
                    nextHeartbeatTime = Time.time + 1.0f;
                    PlayProceduralSound(SoundType.Heartbeat);
                }
            }
            else if (decadeTimer <= 60f)
            {
                hudTimerText.text = $"<color=#FFD54F><b> {timeStr}</b></color>";
                if (timerTransform != null) timerTransform.anchoredPosition = timerBaseAnchoredPos;
            }
            else
            {
                hudTimerText.text = $"<color=#80D8FF><b> {timeStr}</b></color>";
                if (timerTransform != null) timerTransform.anchoredPosition = timerBaseAnchoredPos;
            }
        }

        if (hudMoneyText != null)
        {
            if (currentMoney < thresholdMoney)
                hudMoneyText.text = $"<color=#FF5252><b>{FormatMoney(currentMoney)} (LOW!)</b></color>";
            else
                hudMoneyText.text = $"<color=#69F0AE><b>{FormatMoney(currentMoney)}</b></color>";
        }

        if (hudSpiritText != null)
        {
            if (currentSpirit < thresholdSpirit)
                hudSpiritText.text = $"<color=#FF1744><b>SPIRIT: {currentSpirit:F0}";
            else
                hudSpiritText.text = $"<color=#A7FFEB>SPIRIT: {currentSpirit:F0}%</color>";
        }
    }

    public bool IsIntroScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        string s = sceneName.ToLowerInvariant();
        return s.Equals("intro") || s.Contains("intro");
    }

    public bool IsExcludedScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        string s = sceneName.ToLowerInvariant();
        return s.Contains("intro");
    }

    public bool IsJobScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        string s = sceneName.ToLowerInvariant();
        return s.Equals("jobme") || s.Equals("job_me") || s.Contains("jobme") || s.Contains("job_me");
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isRestarting)
        {
            isRestarting = false;
            hasClockedInThisDecade = false;
            isLateForJob = false;
        }

        if (IsExcludedScene(scene.name))
        {
            if (hudContainer != null) hudContainer.SetActive(false);
            CloseAllModals();
            return;
        }

        if (!isGameOver)
        {
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            if (!isDecadeRunning) isDecadeRunning = true;
        }

        if (IsJobScene(scene.name) && !hasClockedInThisDecade)
        {
            hasClockedInThisDecade = true;
            isLateForJob = false;
            onTimeClockIns++;
            if (jobPromptBanner != null) jobPromptBanner.SetActive(false);
            Debug.Log($"[MoneyManager] Arrived at Job scene ({scene.name}). Auto clocked-in on-time without penalty.");
        }

        if (persistentHUDCanvas != null) persistentHUDCanvas.gameObject.SetActive(!hasRetired);
        if (hudContainer != null) hudContainer.SetActive(!hasRetired);
        if (timerTransform != null) timerTransform.gameObject.SetActive(!hasRetired);

        if (hasRetired)
        {
            homeRetirementCanvas = null;
            homePanelImage = null;
            homeScoreText = null;
            homeRemarksText = null;
            homeRetryButton = null;
            SetHomeCanvasVisible(true);
        }
        else
        {
            SetHomeCanvasVisible(false);
        }

        RefreshSceneMoneyUI();
    }

    public void RefreshSceneMoneyUI()
    {
        string activeScene = SceneManager.GetActiveScene().name;
        if (IsExcludedScene(activeScene)) return;

        MoneyUI[] moneyUIs = FindObjectsOfType<MoneyUI>(true);
        for (int i = 0; i < moneyUIs.Length; i++)
        {
            if (moneyUIs[i] != null) moneyUIs[i].UpdateDisplay(currentMoney);
        }
    }

    private void BuildPersistentUI()
    {
        if (persistentHUDCanvas != null) return;

        GameObject canvasGO = new GameObject("CaspianLifeHUD_Canvas");
        canvasGO.transform.SetParent(transform);

        persistentHUDCanvas = canvasGO.AddComponent<Canvas>();
        persistentHUDCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        persistentHUDCanvas.sortingOrder = 9990;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("_LifeEventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // 1. Top HUD Bar
        hudContainer = new GameObject("TopHUD_Bar");
        hudContainer.transform.SetParent(canvasGO.transform, false);

        RectTransform barRect = hudContainer.AddComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 1f);
        barRect.anchorMax = new Vector2(1f, 1f);
        barRect.pivot = new Vector2(0.5f, 1f);
        barRect.anchoredPosition = new Vector2(0f, 0f);
        barRect.sizeDelta = new Vector2(0f, 50f);

        Image barBg = hudContainer.AddComponent<Image>();
        barBg.color = new Color(0.08f, 0.08f, 0.10f, 0.90f);

        GameObject ageGO = new GameObject("AgeText");
        ageGO.transform.SetParent(hudContainer.transform, false);
        RectTransform ageRect = ageGO.AddComponent<RectTransform>();
        ageRect.anchorMin = new Vector2(0f, 0f);
        ageRect.anchorMax = new Vector2(0.28f, 1f);
        ageRect.offsetMin = new Vector2(25, 0);
        ageRect.offsetMax = Vector2.zero;
        hudAgeText = ageGO.AddComponent<TextMeshProUGUI>();
        hudAgeText.fontSize = 20;
        hudAgeText.alignment = TextAlignmentOptions.MidlineLeft;
        hudAgeText.color = Color.white;

        GameObject timerGO = new GameObject("DecadeTimerText");
        timerGO.transform.SetParent(hudContainer.transform, false);
        timerTransform = timerGO.AddComponent<RectTransform>();
        timerTransform.anchorMin = new Vector2(0.35f, 0f);
        timerTransform.anchorMax = new Vector2(0.65f, 1f);
        timerBaseAnchoredPos = Vector2.zero;
        timerTransform.anchoredPosition = timerBaseAnchoredPos;
        hudTimerText = timerGO.AddComponent<TextMeshProUGUI>();
        hudTimerText.fontSize = 26;
        hudTimerText.alignment = TextAlignmentOptions.Center;
        hudTimerText.color = new Color(0.5f, 0.85f, 1f);

        GameObject moneyGO = new GameObject("MoneyHUDText");
        moneyGO.transform.SetParent(hudContainer.transform, false);
        RectTransform moneyRect = moneyGO.AddComponent<RectTransform>();
        moneyRect.anchorMin = new Vector2(0.68f, 0f);
        moneyRect.anchorMax = new Vector2(0.84f, 1f);
        hudMoneyText = moneyGO.AddComponent<TextMeshProUGUI>();
        hudMoneyText.fontSize = 20;
        hudMoneyText.alignment = TextAlignmentOptions.MidlineRight;
        hudMoneyText.color = new Color(0.4f, 0.95f, 0.6f);

        GameObject spiritGO = new GameObject("SpiritHUDText");
        spiritGO.transform.SetParent(hudContainer.transform, false);
        RectTransform spiritRect = spiritGO.AddComponent<RectTransform>();
        spiritRect.anchorMin = new Vector2(0.85f, 0f);
        spiritRect.anchorMax = new Vector2(1f, 1f);
        spiritRect.offsetMin = Vector2.zero;
        spiritRect.offsetMax = new Vector2(-25, 0);
        hudSpiritText = spiritGO.AddComponent<TextMeshProUGUI>();
        hudSpiritText.fontSize = 20;
        hudSpiritText.alignment = TextAlignmentOptions.MidlineRight;
        hudSpiritText.color = new Color(0.65f, 1f, 0.9f);

        // 2. Job Clock-In Banner
        jobPromptBanner = new GameObject("JobClockIn_Banner");
        jobPromptBanner.transform.SetParent(canvasGO.transform, false);
        RectTransform bannerRect = jobPromptBanner.AddComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0.2f, 1f);
        bannerRect.anchorMax = new Vector2(0.8f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = new Vector2(0f, -55f);
        bannerRect.sizeDelta = new Vector2(0f, 65f);

        Image bannerBg = jobPromptBanner.AddComponent<Image>();
        bannerBg.color = new Color(0.12f, 0.12f, 0.15f, 0.95f);

        GameObject bannerTextGO = new GameObject("BannerText");
        bannerTextGO.transform.SetParent(jobPromptBanner.transform, false);
        RectTransform bTextRect = bannerTextGO.AddComponent<RectTransform>();
        bTextRect.anchorMin = Vector2.zero;
        bTextRect.anchorMax = Vector2.one;
        bTextRect.offsetMin = new Vector2(15, 5);
        bTextRect.offsetMax = new Vector2(-15, -5);
        jobPromptText = bannerTextGO.AddComponent<TextMeshProUGUI>();
        jobPromptText.fontSize = 17;
        jobPromptText.alignment = TextAlignmentOptions.Center;
        jobPromptBanner.SetActive(false);

        // 3. Left Loan Repayment Notification Banner
        BuildLoanBannerLeft(canvasGO.transform);

        // 4. Right Loan Repayment Reminder Banner
        BuildLoanBannerRight(canvasGO.transform);

        // 5. Cycle Start Loan Warning Modal
        BuildCycleStartLoanWarningModal(canvasGO.transform);

        // 6. Modals
        BuildTherapistModal(canvasGO.transform);
        BuildLowFundsBanner(canvasGO.transform);
        BuildDecadeTransitionModal(canvasGO.transform);
        BuildRetirementModal(canvasGO.transform);
        BuildGameOverModal(canvasGO.transform);
    }

    private void BuildLoanBannerLeft(Transform parent)
    {
        loanBannerLeft = new GameObject("LoanBanner_Left");
        loanBannerLeft.transform.SetParent(parent, false);
        RectTransform rect = loanBannerLeft.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.01f, 0.72f);
        rect.anchorMax = new Vector2(0.26f, 0.88f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image bg = loanBannerLeft.AddComponent<Image>();
        bg.color = new Color(0.15f, 0.12f, 0.15f, 0.95f);

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(loanBannerLeft.transform, false);
        RectTransform tRect = textGO.AddComponent<RectTransform>();
        tRect.anchorMin = new Vector2(0f, 0.38f);
        tRect.anchorMax = new Vector2(1f, 1f);
        tRect.offsetMin = new Vector2(10, 5);
        tRect.offsetMax = new Vector2(-10, -5);
        loanBannerLeftText = textGO.AddComponent<TextMeshProUGUI>();
        loanBannerLeftText.fontSize = 16;
        loanBannerLeftText.alignment = TextAlignmentOptions.Center;

        GameObject btnContainer = new GameObject("Buttons");
        btnContainer.transform.SetParent(loanBannerLeft.transform, false);
        RectTransform bRect = btnContainer.AddComponent<RectTransform>();
        bRect.anchorMin = new Vector2(0f, 0f);
        bRect.anchorMax = new Vector2(1f, 0.38f);
        bRect.offsetMin = new Vector2(10, 5);
        bRect.offsetMax = new Vector2(-10, -5);

        HorizontalLayoutGroup hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleCenter;

        Button payBtn = CreateButton(btnContainer.transform, "Pay", new Color(0.1f, 0.55f, 0.3f), PayLoanInstallment);
        Button dismissBtn = CreateButton(btnContainer.transform, "Dismiss", new Color(0.4f, 0.4f, 0.45f), DismissLoanInstallment);

        payBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 85;
        payBtn.gameObject.GetComponent<LayoutElement>().preferredHeight = 32;
        dismissBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 85;
        dismissBtn.gameObject.GetComponent<LayoutElement>().preferredHeight = 32;

        loanBannerLeft.SetActive(false);
    }

    private void BuildLoanBannerRight(Transform parent)
    {
        loanBannerRight = new GameObject("LoanBanner_Right");
        loanBannerRight.transform.SetParent(parent, false);
        RectTransform rect = loanBannerRight.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.74f, 0.72f);
        rect.anchorMax = new Vector2(0.99f, 0.88f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image bg = loanBannerRight.AddComponent<Image>();
        bg.color = new Color(0.22f, 0.10f, 0.10f, 0.96f);

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(loanBannerRight.transform, false);
        RectTransform tRect = textGO.AddComponent<RectTransform>();
        tRect.anchorMin = new Vector2(0f, 0.38f);
        tRect.anchorMax = new Vector2(1f, 1f);
        tRect.offsetMin = new Vector2(10, 5);
        tRect.offsetMax = new Vector2(-10, -5);
        loanBannerRightText = textGO.AddComponent<TextMeshProUGUI>();
        loanBannerRightText.fontSize = 16;
        loanBannerRightText.alignment = TextAlignmentOptions.Center;

        GameObject btnContainer = new GameObject("Buttons");
        btnContainer.transform.SetParent(loanBannerRight.transform, false);
        RectTransform bRect = btnContainer.AddComponent<RectTransform>();
        bRect.anchorMin = new Vector2(0f, 0f);
        bRect.anchorMax = new Vector2(1f, 0.38f);
        bRect.offsetMin = new Vector2(10, 5);
        bRect.offsetMax = new Vector2(-10, -5);

        HorizontalLayoutGroup hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleCenter;

        Button payBtn = CreateButton(btnContainer.transform, "Pay", new Color(0.1f, 0.55f, 0.3f), PayLoanInstallment);
        Button dismissBtn = CreateButton(btnContainer.transform, "Dismiss", new Color(0.4f, 0.4f, 0.45f), DismissLoanInstallment);

        payBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 85;
        payBtn.gameObject.GetComponent<LayoutElement>().preferredHeight = 32;
        dismissBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 85;
        dismissBtn.gameObject.GetComponent<LayoutElement>().preferredHeight = 32;

        loanBannerRight.SetActive(false);
    }

    private void BuildCycleStartLoanWarningModal(Transform parent)
    {
        cycleStartLoanWarningModal = new GameObject("CycleStartLoanWarning_Modal");
        cycleStartLoanWarningModal.transform.SetParent(parent, false);
        RectTransform rect = cycleStartLoanWarningModal.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image backdrop = cycleStartLoanWarningModal.AddComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.8f);

        GameObject box = new GameObject("WarningBox");
        box.transform.SetParent(cycleStartLoanWarningModal.transform, false);
        RectTransform boxRect = box.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(560, 290);
        Image boxImg = box.AddComponent<Image>();
        boxImg.color = new Color(0.15f, 0.12f, 0.16f, 1f);

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(box.transform, false);
        RectTransform tRect = textGO.AddComponent<RectTransform>();
        tRect.anchorMin = new Vector2(0f, 0.30f);
        tRect.anchorMax = new Vector2(1f, 1f);
        tRect.offsetMin = new Vector2(25, 10);
        tRect.offsetMax = new Vector2(-25, -15);
        cycleStartLoanWarningText = textGO.AddComponent<TextMeshProUGUI>();
        cycleStartLoanWarningText.fontSize = 17;
        cycleStartLoanWarningText.alignment = TextAlignmentOptions.Center;
        cycleStartLoanWarningText.enableWordWrapping = true;

        Button okBtn = CreateButton(box.transform, "Understood", new Color(0.15f, 0.55f, 0.35f), DismissCycleStartLoanWarning);
        RectTransform btnRect = okBtn.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.3f, 0.05f);
        btnRect.anchorMax = new Vector2(0.7f, 0.22f);
        btnRect.offsetMin = Vector2.zero;
        btnRect.offsetMax = Vector2.zero;

        cycleStartLoanWarningModal.SetActive(false);
    }

    private void BuildTherapistModal(Transform parent)
    {
        therapistModal = new GameObject("Therapist_Modal");
        therapistModal.transform.SetParent(parent, false);
        RectTransform tRect = therapistModal.AddComponent<RectTransform>();
        tRect.anchorMin = Vector2.zero;
        tRect.anchorMax = Vector2.one;
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;

        Image backdrop = therapistModal.AddComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.85f);

        GameObject box = new GameObject("TherapistBox");
        box.transform.SetParent(therapistModal.transform, false);
        RectTransform boxRect = box.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(660, 340);

        therapistBgImage = box.AddComponent<Image>();
        therapistBgImage.color = new Color(0.14f, 0.14f, 0.18f, 1f);

        GameObject textGO = new GameObject("TherapistText");
        textGO.transform.SetParent(box.transform, false);
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0.32f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(30, 10);
        textRect.offsetMax = new Vector2(-30, -20);

        therapistBodyText = textGO.AddComponent<TextMeshProUGUI>();
        therapistBodyText.fontSize = 17;
        therapistBodyText.alignment = TextAlignmentOptions.Center;
        therapistBodyText.enableWordWrapping = true;

        GameObject btnContainer = new GameObject("Buttons");
        btnContainer.transform.SetParent(box.transform, false);
        RectTransform bRect = btnContainer.AddComponent<RectTransform>();
        bRect.anchorMin = new Vector2(0f, 0f);
        bRect.anchorMax = new Vector2(1f, 0.32f);
        bRect.offsetMin = new Vector2(20, 15);
        bRect.offsetMax = new Vector2(-20, -5);

        HorizontalLayoutGroup hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 20;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleCenter;

        Button payBtn = CreateButton(btnContainer.transform, "Pay 200 AU (Therapy)", new Color(0.1f, 0.55f, 0.3f), PayTherapist);
        Button dismissBtn = CreateButton(btnContainer.transform, "Endure & Dismiss", new Color(0.35f, 0.35f, 0.4f), DismissTherapist);

        payBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 210;
        payBtn.gameObject.GetComponent<LayoutElement>().preferredHeight = 42;
        dismissBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 170;
        dismissBtn.gameObject.GetComponent<LayoutElement>().preferredHeight = 42;

        therapistModal.SetActive(false);
    }

    private void BuildLowFundsBanner(Transform parent)
    {
        lowFundsBanner = new GameObject("LowFunds_Alert");
        lowFundsBanner.transform.SetParent(parent, false);
        RectTransform lfRect = lowFundsBanner.AddComponent<RectTransform>();
        lfRect.anchorMin = new Vector2(0.5f, 0.5f);
        lfRect.anchorMax = new Vector2(0.5f, 0.5f);
        lfRect.pivot = new Vector2(0.5f, 0.5f);
        lfRect.sizeDelta = new Vector2(620, 260);

        lowFundsBgImage = lowFundsBanner.AddComponent<Image>();
        lowFundsBgImage.color = new Color(0.18f, 0.12f, 0.12f, 0.98f);

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(lowFundsBanner.transform, false);
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0.32f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(30, 10);
        textRect.offsetMax = new Vector2(-30, -15);

        TextMeshProUGUI txt = textGO.AddComponent<TextMeshProUGUI>();
        txt.fontSize = 17;
        txt.alignment = TextAlignmentOptions.Center;
        txt.enableWordWrapping = true;
        txt.raycastTarget = false;
        txt.text = "<color=#FF5252><b>⚠️ LOW FUNDS WARNING (Balance < 50 AU)</b></color>\n\n" +
                   "Your cash is critically low! You can visit the Bank to avail a <b>Personal Loan</b>.";

        GameObject btnContainer = new GameObject("Buttons");
        btnContainer.transform.SetParent(lowFundsBanner.transform, false);
        RectTransform bRect = btnContainer.AddComponent<RectTransform>();
        bRect.anchorMin = new Vector2(0f, 0f);
        bRect.anchorMax = new Vector2(1f, 0.32f);
        bRect.offsetMin = new Vector2(20, 15);
        bRect.offsetMax = new Vector2(-20, -5);

        HorizontalLayoutGroup hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 20;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleCenter;

        Button bankBtn = CreateButton(btnContainer.transform, "Visit Bank", new Color(0.15f, 0.45f, 0.7f), OpenBankSceneFromAlert);
        Button dismissBtn = CreateButton(btnContainer.transform, "Dismiss", new Color(0.35f, 0.35f, 0.4f), DismissLowFundsAlert);

        bankBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 160;
        bankBtn.gameObject.GetComponent<LayoutElement>().preferredHeight = 42;
        dismissBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 120;
        dismissBtn.gameObject.GetComponent<LayoutElement>().preferredHeight = 42;

        lowFundsBanner.SetActive(false);
    }

    private void BuildDecadeTransitionModal(Transform parent)
    {
        decadeTransitionModal = new GameObject("DecadeTransition_Modal");
        decadeTransitionModal.transform.SetParent(parent, false);
        RectTransform dtRect = decadeTransitionModal.AddComponent<RectTransform>();
        dtRect.anchorMin = Vector2.zero;
        dtRect.anchorMax = Vector2.one;
        dtRect.offsetMin = Vector2.zero;
        dtRect.offsetMax = Vector2.zero;

        Image backdrop = decadeTransitionModal.AddComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.85f);

        GameObject box = new GameObject("DecadeBox");
        box.transform.SetParent(decadeTransitionModal.transform, false);
        RectTransform boxRect = box.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(760, 500);
        decadeTransitionBgImage = box.AddComponent<Image>();
        decadeTransitionBgImage.color = new Color(0.10f, 0.12f, 0.16f, 1f);

        GameObject textGO = new GameObject("DecadeText");
        textGO.transform.SetParent(box.transform, false);
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0.22f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(40, 10);
        textRect.offsetMax = new Vector2(-40, -24);
        decadeTransitionText = textGO.AddComponent<TextMeshProUGUI>();
        decadeTransitionText.fontSize = 17;
        decadeTransitionText.alignment = TextAlignmentOptions.Top;
        decadeTransitionText.enableWordWrapping = true;

        GameObject btnGO = new GameObject("BeginNextDecadeBtn");
        btnGO.transform.SetParent(box.transform, false);
        RectTransform btnRect = btnGO.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.20f, 0.04f);
        btnRect.anchorMax = new Vector2(0.80f, 0.18f);
        btnRect.offsetMin = Vector2.zero;
        btnRect.offsetMax = Vector2.zero;
        Image btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.15f, 0.65f, 0.35f);
        Button nextDecadeBtn = btnGO.AddComponent<Button>();
        nextDecadeBtn.onClick.AddListener(BeginNextDecade);

        GameObject btnLbl = new GameObject("Label");
        btnLbl.transform.SetParent(btnGO.transform, false);
        RectTransform lblRect = btnLbl.AddComponent<RectTransform>();
        lblRect.anchorMin = Vector2.zero;
        lblRect.anchorMax = Vector2.one;
        lblRect.offsetMin = Vector2.zero;
        lblRect.offsetMax = Vector2.zero;
        TextMeshProUGUI btnTxt = btnLbl.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "<b>Begin Next Decade</b>";
        btnTxt.fontSize = 18;
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = Color.white;

        decadeTransitionModal.SetActive(false);
    }

    private void BuildRetirementModal(Transform parent)
    {
        retirementModal = new GameObject("Retirement_Modal");
        retirementModal.transform.SetParent(parent, false);
        RectTransform rRect = retirementModal.AddComponent<RectTransform>();
        rRect.anchorMin = Vector2.zero;
        rRect.anchorMax = Vector2.one;
        rRect.offsetMin = Vector2.zero;
        rRect.offsetMax = Vector2.zero;

        Image backdrop = retirementModal.AddComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.92f);

        GameObject box = new GameObject("RetirementBox");
        box.transform.SetParent(retirementModal.transform, false);
        RectTransform boxRect = box.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(800, 560);
        retirementBgImage = box.AddComponent<Image>();
        retirementBgImage.color = new Color(0.10f, 0.11f, 0.15f, 1f);

        GameObject textGO = new GameObject("RetirementText");
        textGO.transform.SetParent(box.transform, false);
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0.20f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(30, 10);
        textRect.offsetMax = new Vector2(-30, -20);
        retirementScoreText = textGO.AddComponent<TextMeshProUGUI>();
        retirementScoreText.fontSize = 17;
        retirementScoreText.alignment = TextAlignmentOptions.Center;
        retirementScoreText.enableWordWrapping = true;

        GameObject btnGO = new GameObject("RestartBtn");
        btnGO.transform.SetParent(box.transform, false);
        RectTransform btnRect = btnGO.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.20f, 0.04f);
        btnRect.anchorMax = new Vector2(0.80f, 0.17f);
        btnRect.offsetMin = Vector2.zero;
        btnRect.offsetMax = Vector2.zero;
        Image btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.6f, 0.85f);
        Button restartBtn = btnGO.AddComponent<Button>();
        restartBtn.onClick.AddListener(RestartLifeSimulation);

        GameObject btnLbl = new GameObject("Label");
        btnLbl.transform.SetParent(btnGO.transform, false);
        RectTransform lblRect = btnLbl.AddComponent<RectTransform>();
        lblRect.anchorMin = Vector2.zero;
        lblRect.anchorMax = Vector2.one;
        lblRect.offsetMin = Vector2.zero;
        lblRect.offsetMax = Vector2.zero;
        TextMeshProUGUI btnTxt = btnLbl.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "<b>Restart Life Simulation</b>";
        btnTxt.fontSize = 18;
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = Color.white;

        retirementModal.SetActive(false);
    }

    private void BuildGameOverModal(Transform parent)
    {
        gameOverModal = new GameObject("GameOver_Modal");
        gameOverModal.transform.SetParent(parent, false);
        RectTransform goRect = gameOverModal.AddComponent<RectTransform>();
        goRect.anchorMin = Vector2.zero;
        goRect.anchorMax = Vector2.one;
        goRect.offsetMin = Vector2.zero;
        goRect.offsetMax = Vector2.zero;

        Image backdrop = gameOverModal.AddComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.95f);

        GameObject box = new GameObject("GameOverBox");
        box.transform.SetParent(gameOverModal.transform, false);
        RectTransform boxRect = box.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(700, 440);
        Image boxImg = box.AddComponent<Image>();
        boxImg.color = new Color(0.15f, 0.10f, 0.10f, 1f);

        GameObject textGO = new GameObject("ReasonText");
        textGO.transform.SetParent(box.transform, false);
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0.25f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(30, 10);
        textRect.offsetMax = new Vector2(-30, -20);
        gameOverReasonText = textGO.AddComponent<TextMeshProUGUI>();
        gameOverReasonText.fontSize = 17;
        gameOverReasonText.alignment = TextAlignmentOptions.Center;
        gameOverReasonText.enableWordWrapping = true;

        GameObject btnGO = new GameObject("RestartBtn");
        btnGO.transform.SetParent(box.transform, false);
        RectTransform btnRect = btnGO.AddComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.25f, 0.05f);
        btnRect.anchorMax = new Vector2(0.75f, 0.20f);
        btnRect.offsetMin = Vector2.zero;
        btnRect.offsetMax = Vector2.zero;
        Image btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.8f, 0.2f, 0.2f);
        Button restartBtn = btnGO.AddComponent<Button>();
        restartBtn.onClick.AddListener(RestartLifeSimulation);

        GameObject btnLbl = new GameObject("Label");
        btnLbl.transform.SetParent(btnGO.transform, false);
        RectTransform lblRect = btnLbl.AddComponent<RectTransform>();
        lblRect.anchorMin = Vector2.zero;
        lblRect.anchorMax = Vector2.one;
        lblRect.offsetMin = Vector2.zero;
        lblRect.offsetMax = Vector2.zero;
        TextMeshProUGUI btnTxt = btnLbl.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "<b>Try Again</b>";
        btnTxt.fontSize = 18;
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.color = Color.white;

        gameOverModal.SetActive(false);
    }

    private Button CreateButton(Transform parent, string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnGO = new GameObject(label.Replace(" ", ""));
        btnGO.transform.SetParent(parent, false);

        Image img = btnGO.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnGO.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = bgColor;
        cb.highlightedColor = bgColor * 1.25f;
        cb.pressedColor = bgColor * 0.8f;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        GameObject textGO = new GameObject("Label");
        textGO.transform.SetParent(btnGO.transform, false);
        RectTransform tr = textGO.AddComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        TextMeshProUGUI txt = textGO.AddComponent<TextMeshProUGUI>();
        txt.fontSize = 16;
        txt.text = $"<b>{label}</b>";
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;

        return btn;
    }

    private void InitializeAudio()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    public void PlayProceduralSound(SoundType type)
    {
        if (audioSource == null) return;
        AudioClip clip = GenerateSoundClip(type);
        if (clip != null) audioSource.PlayOneShot(clip);
    }

    public enum SoundType { Click, CashDing, Chime, Tick, Heartbeat, ErrorBuzzer, DecadeFanfare }

    private AudioClip GenerateSoundClip(SoundType type)
    {
        int sampleRate = 44100;
        float duration = 0.2f;
        float[] samples;

        switch (type)
        {
            case SoundType.Click:
                duration = 0.04f;
                samples = new float[(int)(sampleRate * duration)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / sampleRate;
                    samples[i] = Mathf.Sin(2f * Mathf.PI * 1200f * t) * (1f - (t / duration)) * 0.25f;
                }
                break;
            case SoundType.CashDing:
                duration = 0.35f;
                samples = new float[(int)(sampleRate * duration)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / sampleRate;
                    float wave = Mathf.Sin(2f * Mathf.PI * 987.77f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1318.5f * t);
                    samples[i] = wave * (1f - (t / duration)) * 0.3f;
                }
                break;
            case SoundType.Chime:
                duration = 0.4f;
                samples = new float[(int)(sampleRate * duration)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / sampleRate;
                    float wave = Mathf.Sin(2f * Mathf.PI * 880f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 1760f * t);
                    samples[i] = wave * Mathf.Exp(-t * 8f) * 0.35f;
                }
                break;
            case SoundType.Tick:
                duration = 0.05f;
                samples = new float[(int)(sampleRate * duration)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / sampleRate;
                    samples[i] = (UnityEngine.Random.value * 2f - 1f) * (1f - (t / duration)) * 0.15f;
                }
                break;
            case SoundType.Heartbeat:
                duration = 0.25f;
                samples = new float[(int)(sampleRate * duration)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / sampleRate;
                    float env = Mathf.Sin(Mathf.PI * (t / duration));
                    samples[i] = Mathf.Sin(2f * Mathf.PI * 75f * t) * env * 0.5f;
                }
                break;
            case SoundType.ErrorBuzzer:
                duration = 0.3f;
                samples = new float[(int)(sampleRate * duration)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / sampleRate;
                    float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 160f * t));
                    samples[i] = square * (1f - (t / duration)) * 0.25f;
                }
                break;
            case SoundType.DecadeFanfare:
                duration = 0.8f;
                samples = new float[(int)(sampleRate * duration)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / sampleRate;
                    float freq = t < 0.2f ? 523.25f : (t < 0.4f ? 659.25f : 783.99f);
                    float env = 1f - (t / duration);
                    samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.35f;
                }
                break;
            default:
                return null;
        }

        AudioClip clip = AudioClip.Create("SynthSound_" + type, samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}