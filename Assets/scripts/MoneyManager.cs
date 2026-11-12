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
/// 
/// Key Mechanics Implemented:
/// 1. Economy & Vitals: Start AU = 100, Start Spirit = 100, Start Age = 25.
/// 2. Thresholds: AU Threshold = 50 (triggers Bank Loan Alert), Spirit Threshold = 20 (triggers Therapist Modal for 100 AU).
/// 3. 10-Minute Decade Cycle: 600s per decade. Total 4 decades (Age 25 -> 35 -> 45 -> 55 -> 65 Retirement).
/// 4. First-Minute Job Clock-In: 60s urgent timer. Clocking in on time gives full 150 AU salary; late arrival incurs -50 AU penalty.
/// 5. Career & Inflation Progression:
///    - Decade 1 (Age 25-35): Salary = 150 AU, Game Cost = 200 AU.
///    - Decade 2 (Age 35-45): Salary = 320 AU (+170), Game Cost = 250 AU.
///    - Decade 3 (Age 45-55): Salary = 500 AU (+180), Game Cost = 320 AU.
///    - Decade 4 (Age 55-65): Salary = 700 AU (+200), Game Cost = 400 AU.
/// 6. Bank Investments (10, 20, 30 Years): Tracked centrally. Matured principal + interest is paid out when decades pass.
/// 7. 10 Years Pass Screen: Highlights investment payouts, promotions, and economic inflation.
/// 8. Retirement & Settlement: Calculated at Age 65 based on Wealth, Mental Wellbeing, Investment Acumen, and Work Ethic.
/// 9. Thrill & Urgency: Red pulsing text, position jitters when time < 30s, and procedural sound synthesizer.
/// 10. Modular Customization: Every panel has Sprite slots in the Inspector for easy user canvas image replacement.
/// 11. Strictly Excludes: Sea, Platformer, and Intro scenes (HUD/Timer is hidden and disabled in Intro alone; no money/spirit required in Sea/Platformer).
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

    [Header("Warning Thresholds")]
    [Tooltip("Money threshold in AU. Below this, prompts player to avail bank loan (default 50 AU).")]
    [SerializeField] private float thresholdMoney = 50f;

    [Tooltip("Spirit threshold. Below this, triggers emergency therapist popup (default 20).")]
    [SerializeField] private float thresholdSpirit = 20f;

    [Header("Decade Cycles & Timers")]
    [Tooltip("Duration of each decade in seconds (default 600s = 10 minutes).")]
    [SerializeField] public float cycleDurationSeconds = 180f;

    [Tooltip("Window in seconds at the start of each decade to clock in to Job (default 60s).")]
    [SerializeField] private float firstMinuteJobWindowSeconds = 20f;

    [Tooltip("Total number of 10-year decades before retirement (default 4 decades = Age 65).")]
    [SerializeField] private int totalDecades = 4;

    [Tooltip("Years added per cycle (default 10 years).")]
    [SerializeField] private int yearsPerDecade = 10;

    [Header("Salary Progression (Per Decade)")]
    [Tooltip("Base salary earned at Job for each decade (Decade 1 = 150 AU, Decade 2 = 320 AU [+170], etc.).")]
    [SerializeField] private float[] decadeSalaries = new float[] { 150f, 320f, 500f, 700f };

    [Tooltip("Penalty deducted from salary if player clocks in late to Job (Decade 1 = 50 AU).")]
    [SerializeField] private float[] decadeLatePenalties = new float[] { 50f, 75f, 100f, 150f };

    [Header("Shop & Inflation (Per Decade)")]
    [Tooltip("Cost of games/entertainment in Shop per decade (Decade 1 = 200 AU, Decade 2 = 250 AU [inflation], etc.).")]
    [SerializeField] private float[] decadeGameCosts = new float[] { 200f, 250f, 320f, 400f };

    [Header("Spirit Drain & Therapy")]
    [Tooltip("Passive spirit drain rate per second from life stress (default 0 / sec; spirit is drained by Job plays).")]
    [SerializeField] private float passiveSpiritDrainPerSecond = 0f;

    [Tooltip("Cost to visit the therapist when mental health drops below threshold (default 100 AU).")]
    [SerializeField] private float therapistCost = 100f;

    [Tooltip("Amount of Spirit restored by a therapy session (default 100 to fully recover).")]
    [SerializeField] private float therapistRestoreAmount = 300f;

    [Header("Currency & Text Formatting")]
    [SerializeField] private string currencySymbol = "AU ";

    [Header("Customizable UI Images (Optional Replacement Sprites)")]
    [Tooltip("Optional custom background sprite for the Therapist modal.")]
    public Sprite customTherapistPopupSprite;
    [Tooltip("Optional custom background sprite for the 10-Years-Pass screen.")]
    public Sprite customDecadeTransitionSprite;
    [Tooltip("Optional custom background sprite for the Retirement Settlement screen.")]
    public Sprite customRetirementSprite;
    [Tooltip("Optional custom background sprite for the Low-Funds Loan alert.")]
    public Sprite customLowFundsSprite;

    // =========================================================================
    // RUNTIME STATE
    // =========================================================================
    [Header("Live State (Read-Only)")]
    [SerializeField] private float currentMoney = 100f;
    [SerializeField] private float currentSpirit = 100f;
    [SerializeField] private int currentAge = 25;
    [SerializeField] private int currentDecadeIndex = 0; // 0 = Decade 1 (Age 25-35)
    [SerializeField] private float decadeTimer = 600f;
    [SerializeField] private bool isDecadeRunning = true;
    [SerializeField] private bool hasClockedInThisDecade = false;
    [SerializeField] private bool isLateForJob = false;
    [SerializeField] private bool isTherapistModalOpen = false;
    [SerializeField] private bool isLowFundsAlertOpen = false;
    [SerializeField] private bool isGameOver = false;

    // =========================================================================
    // PERSISTENT BANK DATA STORAGE
    // =========================================================================
    [System.Serializable]
    public class BankRecord
    {
        public int product; // 0 = FD, 1 = Loan, 2 = EmergencyFund
        public float amount;
        public int durationYears;
        public float interestRate;
        public float calculatedValue;
        public string status;
        public string timestamp;

        public BankRecord() { }

        public BankRecord(int prod, float amt, int tenure, float rate, float calcVal, string stat, string time = "Just Now")
        {
            product = prod;
            amount = amt;
            durationYears = tenure;
            interestRate = rate;
            calculatedValue = calcVal;
            status = stat;
            timestamp = time;
        }
    }

    [Header("Persistent Bank Data")]
    [SerializeField] private List<BankRecord> savedFdHistory = new List<BankRecord>();
    [SerializeField] private List<BankRecord> savedLoanHistory = new List<BankRecord>();
    [SerializeField] private List<BankRecord> savedEmergencyHistory = new List<BankRecord>();
    [SerializeField] private float savedActiveFdAmount = 20000f;
    [SerializeField] private float savedActiveLoanAmount = 100000f;
    [SerializeField] private float savedActiveEmergencyAmount = 45000f;
    [SerializeField] private int savedCreditScore = 780;
    [SerializeField] private float savedNetWorth = 1000f;
    [SerializeField] private bool hasSavedBankData = false;

    public bool HasSavedBankData => hasSavedBankData;
    public List<BankRecord> SavedFdHistory => savedFdHistory;
    public List<BankRecord> SavedLoanHistory => savedLoanHistory;
    public List<BankRecord> SavedEmergencyHistory => savedEmergencyHistory;
    public float SavedActiveFdAmount => savedActiveFdAmount;
    public float SavedActiveLoanAmount => savedActiveLoanAmount;
    public float SavedActiveEmergencyAmount => savedActiveEmergencyAmount;
    public int SavedCreditScore => savedCreditScore;
    public float SavedNetWorth => savedNetWorth;

    public void SaveBankData(List<BankRecord> fd, List<BankRecord> loans, List<BankRecord> emg, float activeFd, float activeLoan, float activeEmg, int credit, float netWorth)
    {
        savedFdHistory = new List<BankRecord>(fd);
        savedLoanHistory = new List<BankRecord>(loans);
        savedEmergencyHistory = new List<BankRecord>(emg);
        savedActiveFdAmount = activeFd;
        savedActiveLoanAmount = activeLoan;
        savedActiveEmergencyAmount = activeEmg;
        savedCreditScore = credit;
        savedNetWorth = netWorth;
        hasSavedBankData = true;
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

    // Career & Statistics
    private float totalLifetimeEarnings = 0f;
    private float totalInvestmentPayouts = 0f;
    private int completedJobShifts = 0;
    private int onTimeClockIns = 0;
    private int lateClockIns = 0;
    private int therapistVisits = 0;

    // Events
    public static event Action<float> OnMoneyChanged;
    public static event Action<float> OnSpiritChanged;
    public static event Action<int> OnAgeChanged;
    public static event Action<int> OnDecadeChanged;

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

    // Popups
    private GameObject jobPromptBanner;
    private TextMeshProUGUI jobPromptText;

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
        if (isGameOver) return;

        string activeScene = SceneManager.GetActiveScene().name;
        if (IsExcludedScene(activeScene))
        {
            if (hudContainer != null && hudContainer.activeSelf)
                hudContainer.SetActive(false);
            return;
        }

        if (hudContainer != null && !hudContainer.activeSelf)
            hudContainer.SetActive(true);

        // Timer is disabled in Intro scene alone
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

        // 2. Passive Spirit Drain (Life stress)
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
        if (currentMoney < thresholdMoney && !isLowFundsAlertOpen && !isTherapistModalOpen)
        {
            TriggerLowFundsAlert();
        }

        // 5. Job Clock-In Prompt (First minute window)
        UpdateJobClockInLogic();

        // 6. UI Update & Tension Jitters
        UpdateHUDVisuals();

        // 7. Decade Completion (10 minutes up)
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
        currentDecadeIndex = 0;
        decadeTimer = cycleDurationSeconds;
        isDecadeRunning = true;
        hasClockedInThisDecade = false;
        isLateForJob = false;
        isTherapistModalOpen = false;
        isLowFundsAlertOpen = false;

        activeInvestments.Clear();
        totalLifetimeEarnings = 0f;
        totalInvestmentPayouts = 0f;
        completedJobShifts = 0;
        onTimeClockIns = 0;
        lateClockIns = 0;
        therapistVisits = 0;

        OnMoneyChanged?.Invoke(currentMoney);
        OnSpiritChanged?.Invoke(currentSpirit);
        OnAgeChanged?.Invoke(currentAge);
        OnDecadeChanged?.Invoke(currentDecadeIndex);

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

    // Spirit cost per decade for job plays (scales up each decade to make survival harder)
    [Header("Spirit Costs Per Decade")]
    [Tooltip("Spirit drained each time the player does a Job play, per decade (50, 75, 100, 125).")]
    [SerializeField] private float[] decadeJobSpiritCosts = new float[] { 50f, 75f, 100f, 125f };

    public void AddSpirit(float amount)
    {
        if (amount <= 0f) return;

        // Spirit has NO upper cap — starts at 100, can grow beyond 100 from mini-games
        currentSpirit = Mathf.Max(0f, currentSpirit + amount);
        PlayProceduralSound(SoundType.Chime);
        Debug.Log($"[MoneyManager] Restored Spirit +{amount:F0}. Current Spirit: {currentSpirit:F0}");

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

    /// <summary>
    /// Called when Caspian does a job play. Drains spirit by the decade-scaled cost (50/75/100/125).
    /// If spirit drops below 20 and they can't afford therapist, Game Over.
    /// </summary>
    public void DrainSpiritForJob()
    {
        int idx = Mathf.Clamp(currentDecadeIndex, 0, decadeJobSpiritCosts.Length - 1);
        float cost = decadeJobSpiritCosts[idx];
        DrainSpirit(cost);
        Debug.Log($"[MoneyManager] Job play drained {cost:F0} spirit (Decade {currentDecadeIndex + 1}). Current Spirit: {currentSpirit:F0}");
    }

    /// <summary>
    /// Called when a mini-game ends. Each score point adds 1 spirit (no upper limit).
    /// Applicable to: Platformer (apples), Sea (pearls), CarGame (hearts + coins).
    /// </summary>
    public void AddSpiritFromGame(int score)
    {
        if (score <= 0) return;
        float spiritGained = score * 1f;
        AddSpirit(spiritGained);
        Debug.Log($"[MoneyManager] Gained +{spiritGained:F0} Spirit from mini-game score {score}. Current Spirit: {currentSpirit:F0}");
    }

    /// <summary>
    /// Legacy alias kept for compatibility — use DrainSpiritForJob() instead.
    /// </summary>
    public void RecordJobPlay()
    {
        DrainSpiritForJob();
    }

    /// <summary>
    /// Legacy alias kept for compatibility — use AddSpiritFromGame() instead.
    /// </summary>
    public void AddSpiritForGamePoints(int points)
    {
        AddSpiritFromGame(points);
    }

    /// <summary>
    /// Verifies if spirit is below threshold (< 20) and whether therapist can be availed.
    /// If therapist cannot be availed (money < therapistCost), triggers Game Over immediately.
    /// </summary>
    public void CheckSpiritAndTherapistCondition()
    {
        if (isGameOver) return;

        if (currentSpirit < thresholdSpirit)
        {
            // If less than 20 and cannot avail therapist (cost is 100 AU) -> Game Over!
            if (currentMoney < therapistCost)
            {
                TriggerGameOverModal($"Spirit dropped to {currentSpirit:F0}% (below critical 20%) and you only have {FormatMoney(currentMoney)} (need {FormatMoney(therapistCost)} to avail a therapist).");
            }
            else
            {
                TriggerTherapistModal();
            }
        }
    }

    public void SetSpirit(float amount)
    {
        currentSpirit = Mathf.Clamp(amount, 0f, 100f);
        OnSpiritChanged?.Invoke(currentSpirit);
        RefreshSceneMoneyUI();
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

        float timePassedThisDecade = cycleDurationSeconds - decadeTimer;

        // Inside the first-minute window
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
                                         $"Full Pay: <b>{FormatMoney(GetCurrentDecadeSalary())}</b>  " +
                                         $"(Late Penalty: <color=#FF5252>-{FormatMoney(GetLateJobPenalty())}</color>)";
                }
            }

            // Ticking sound during urgent last 10 seconds of clock-in window
            if (secondsLeftToClockIn <= 10f && Time.time >= nextUrgentTickTime)
            {
                nextUrgentTickTime = Time.time + 1f;
                PlayProceduralSound(SoundType.Tick);
            }
        }
        else
        {
            // Clock-in window expired! Caspian is officially late for this decade's job shift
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
                                         $"You missed the on-time deadline! A penalty of <b>-{FormatMoney(GetLateJobPenalty())}</b> will be docked from your wage.";
                }
            }
        }
    }

    /// <summary>
    /// Called when Caspian arrives and starts working at the Office/Job.
    /// </summary>
    public void RecordJobClockIn()
    {
        if (hasClockedInThisDecade) return;

        hasClockedInThisDecade = true;
        float timePassed = cycleDurationSeconds - decadeTimer;

        if (timePassed <= firstMinuteJobWindowSeconds)
        {
            isLateForJob = false;
            onTimeClockIns++;
            PlayProceduralSound(SoundType.Chime);
            Debug.Log("[MoneyManager] Caspian clocked in ON TIME! Full salary guaranteed.");
        }
        else
        {
            isLateForJob = true;
            Debug.LogWarning("[MoneyManager] Caspian clocked in LATE! Late penalty will be applied.");
        }

        if (jobPromptBanner != null)
            jobPromptBanner.SetActive(false);
    }

    /// <summary>
    /// Called when the player finishes their job shift.
    /// </summary>
    public void RecordJobCompleted()
    {
        completedJobShifts++;
    }

    // =========================================================================
    // BANK INVESTMENTS (10, 20, 30 YEARS)
    // =========================================================================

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
        Debug.Log($"[MoneyManager] Registered {tenureYears}-year Fixed Deposit: Principal {FormatMoney(principal)}, Matures at Age {record.matureAge} for {FormatMoney(maturityValue)}");
    }

    // =========================================================================
    // DECADE TRANSITION & RETIREMENT
    // =========================================================================

    private void EndCurrentDecade()
    {
        isDecadeRunning = false;
        decadeTimer = 0f;

        int previousAge = currentAge;
        currentAge += yearsPerDecade;
        currentDecadeIndex++;

        OnAgeChanged?.Invoke(currentAge);
        OnDecadeChanged?.Invoke(currentDecadeIndex);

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
            }
        }

        if (totalMaturedPayout > 0f)
        {
            currentMoney += totalMaturedPayout;
            totalInvestmentPayouts += totalMaturedPayout;
            OnMoneyChanged?.Invoke(currentMoney);
        }

        PlayProceduralSound(SoundType.DecadeFanfare);

        // Check if Retirement reached (Age 65 / after 4 decades)
        if (currentDecadeIndex >= totalDecades)
        {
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

        Debug.Log($"[MoneyManager] Starting Decade {currentDecadeIndex + 1} at Age {currentAge}. Salary: {FormatMoney(GetCurrentDecadeSalary())}, Games: {FormatMoney(GetCurrentGameCost())}");

        RefreshSceneMoneyUI();
    }

    private void ShowDecadeTransitionScreen(int fromAge, int toAge, float maturedPayout, int maturedCount)
    {
        if (decadeTransitionModal == null) return;

        decadeTransitionModal.SetActive(true);

        if (decadeTransitionBgImage != null && customDecadeTransitionSprite != null)
            decadeTransitionBgImage.sprite = customDecadeTransitionSprite;

        string payoutLine = maturedCount > 0
            ? $"<color=#69F0AE><b>💰 Investment Return:</b> {FormatMoney(maturedPayout)} from {maturedCount} matured Fixed Deposit(s)!</color>\n"
            : $"<color=#B0BEC5><i>No investments matured this decade.</i></color>\n";

        float nextSalary = GetCurrentDecadeSalary();
        float nextGameCost = GetCurrentGameCost();

        if (decadeTransitionText != null)
        {
            decadeTransitionText.text =
                $"<size=140%><b>10 YEARS HAVE PASSED...</b></size>\n" +
                $"<color=#FFE082>You have aged from <b>{fromAge}</b> to <b>{toAge} Years Old</b>.</color>\n\n" +
                $"{payoutLine}\n" +
                $"<size=115%><b>📈 Career & Economy Update:</b></size>\n" +
                $"• Promoted Base Salary: <color=#69F0AE><b>{FormatMoney(nextSalary)}</b></color> (Increased!)\n" +
                $"• Market Inflation: Entertainment & Games now cost <color=#FF8A80><b>{FormatMoney(nextGameCost)}</b></color>\n" +
                $"• Mental Wellbeing: Spirit is at <color={(currentSpirit <= 20 ? "#FF5252" : "#A7FFEB")}><b>{currentSpirit:F0}%</b></color>\n" +
                $"• Active Bank Balance: <color=#A7FFEB><b>{FormatMoney(currentMoney)}</b></color>\n\n" +
                $"<i>Can you balance health, work diligence, and wealth for the coming decade?</i>";
        }
    }

    private void TriggerRetirementScreen()
    {
        if (retirementModal == null) return;

        retirementModal.SetActive(true);

        if (retirementBgImage != null && customRetirementSprite != null)
            retirementBgImage.sprite = customRetirementSprite;

        // Calculate comprehensive life score
        float wealthScore = currentMoney * 2.0f;
        float spiritScore = currentSpirit * 25.0f;
        float investmentScore = totalInvestmentPayouts * 1.5f;
        float careerScore = (onTimeClockIns * 150f) - (lateClockIns * 80f) + (completedJobShifts * 100f);

        float finalLifeScore = Mathf.Max(0f, wealthScore + spiritScore + investmentScore + careerScore);

        // Title outcome
        string title;
        string titleColor;
        if (currentMoney >= 800f && currentSpirit >= 60f)
        {
            title = "🏆 GOLDEN YEARS: FINANCIALLY FREE & HAPPY";
            titleColor = "#FFD700";
        }
        else if (currentMoney >= 800f && currentSpirit < 40f)
        {
            title = "💼 THE STRESSED MOGUL: WEALTHY BUT BURNED OUT";
            titleColor = "#FF9100";
        }
        else if (currentMoney < 300f && currentSpirit >= 65f)
        {
            title = "🧘 SIMPLE & SERENE: MINIMALIST PEACE";
            titleColor = "#69F0AE";
        }
        else if (currentMoney < 150f && currentSpirit < 30f)
        {
            title = "📉 BANKRUPT & EXHAUSTED: THE SYSTEM WON";
            titleColor = "#FF1744";
        }
        else
        {
            title = "🌟 COMFORTABLE CASPIAN: A LIFE WELL LIVED";
            titleColor = "#40C4FF";
        }

        if (retirementScoreText != null)
        {
            retirementScoreText.text =
                $"<size=140%><b>🎉 CASPIAN'S RETIREMENT & SETTLEMENT 🎉</b></size>\n" +
                $"<size=115%>Age: <b>65 Years Old</b>  |  Career Span: <b>40 Years (4 Decades)</b></size>\n\n" +
                $"<size=125%><color={titleColor}><b>{title}</b></color></size>\n\n" +
                $"<size=135%><b>FINAL LIFE SCORE: {finalLifeScore:N0} POINTS</b></size>\n\n" +
                $"<b>Financial & Wellbeing Breakdown:</b>\n" +
                $"• Final Liquid Wealth: <color=#69F0AE><b>{FormatMoney(currentMoney)}</b></color> (+{wealthScore:N0} pts)\n" +
                $"• Final Mental Spirit: <color=#A7FFEB><b>{currentSpirit:F0}%</b></color> (+{spiritScore:N0} pts)\n" +
                $"• Lifetime Investment Returns: <color=#FFE082><b>{FormatMoney(totalInvestmentPayouts)}</b></color> (+{investmentScore:N0} pts)\n" +
                $"• Career Clock-ins: <b>{onTimeClockIns} On-Time</b> vs <color=#FF8A80><b>{lateClockIns} Late</b></color>\n" +
                $"• Emergency Therapy Sessions: <b>{therapistVisits}</b>";
        }
    }

    // =========================================================================
    // THERAPIST & LOW FUNDS MODALS
    // =========================================================================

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
                    $"<color=#FF5252><b>⚠️ MENTAL HEALTH CRISIS!</b></color>\n\n" +
                    $"Caspian's Spirit has plummeted to <color=#FF1744><b>{currentSpirit:F0}%</b></color> (Below Critical Threshold {thresholdSpirit:F0}%).\n\n" +
                    $"Excessive work, debt, or lack of leisure has led to severe burnout!\n\n" +
                    $"Consult a licensed therapist for <b>{FormatMoney(therapistCost)}</b> to restore <b>+{therapistRestoreAmount:F0}% Spirit</b>?";
            }
        }
    }

    public void PayTherapist()
    {
        if (currentMoney >= therapistCost)
        {
            currentMoney -= therapistCost;
            currentSpirit = 100f; // Fully restore spirit
            therapistVisits++;

            PlayProceduralSound(SoundType.Chime);
            Debug.Log($"[MoneyManager] Therapy session completed. Restored Spirit to {currentSpirit:F0}%.");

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

            TriggerGameOverModal($"Spirit dropped to {currentSpirit:F0}% (below critical 20%) and you could not afford the therapist (Cost: {FormatMoney(therapistCost)}, Balance: {FormatMoney(currentMoney)}). Game Over!");
        }
    }

    public void DismissTherapist()
    {
        isTherapistModalOpen = false;
        if (therapistModal != null) therapistModal.SetActive(false);

        // If less than 20 and refuses/cannot avail therapist -> Game Over
        if (currentSpirit < thresholdSpirit)
        {
            TriggerGameOverModal($"You dismissed the therapist while Spirit was at {currentSpirit:F0}% (below 20%). Caspian collapsed from complete burnout!");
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
                    $"<size=170%><color=#FF1744><b>💀 GAME OVER 💀</b></color></size>\n\n" +
                    $"<size=125%><color=#FFE082><b>MENTAL HEALTH BREAKDOWN</b></color></size>\n\n" +
                    $"<color=#E0E0E0>{reason}</color>\n\n" +
                    $"<b>Final Life Status:</b>\n" +
                    $"• Spirit: <color=#FF1744><b>{currentSpirit:F0}%</b></color> (Threshold: 20%)\n" +
                    $"• Bank Balance: <color=#69F0AE><b>{FormatMoney(currentMoney)}</b></color>\n" +
                    $"• Age: <b>{currentAge} Years Old</b> (Decade {currentDecadeIndex + 1}/{totalDecades})";
            }
        }

        PlayProceduralSound(SoundType.ErrorBuzzer);
        Time.timeScale = 0f;
    }

    public void RestartLifeSimulation()
    {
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
        if (therapistModal != null) therapistModal.SetActive(false);
        if (lowFundsBanner != null) lowFundsBanner.SetActive(false);
        if (decadeTransitionModal != null) decadeTransitionModal.SetActive(false);
        if (retirementModal != null) retirementModal.SetActive(false);
        if (gameOverModal != null) gameOverModal.SetActive(false);

        isTherapistModalOpen = false;
        isLowFundsAlertOpen = false;
    }

    // =========================================================================
    // UI VISUALS & JITTER TENSION EFFECTS
    // =========================================================================

    private void UpdateHUDVisuals()
    {
        if (hudAgeText != null)
            hudAgeText.text = $"AGE: {currentAge}  |  DECADE {currentDecadeIndex + 1}/{totalDecades}";

        int minutes = Mathf.FloorToInt(decadeTimer / 60f);
        int seconds = Mathf.FloorToInt(decadeTimer % 60f);
        string timeStr = $"{minutes:D2}:{seconds:D2}";

        if (hudTimerText != null)
        {
            if (decadeTimer <= 30f)
            {
                // CRITICAL JITTER & FLASHING BLOOD RED
                hudTimerText.text = $"<color=#FF1744><b>⏳ {timeStr}</b></color>";

                // Jitter effect: shake the timer slightly
                if (timerTransform != null)
                {
                    float jitterX = UnityEngine.Random.Range(-2.5f, 2.5f);
                    float jitterY = UnityEngine.Random.Range(-2.5f, 2.5f);
                    timerTransform.anchoredPosition = timerBaseAnchoredPos + new Vector2(jitterX, jitterY);
                }

                // Heartbeat tension sound every second in last 20 seconds
                if (Time.time >= nextHeartbeatTime)
                {
                    nextHeartbeatTime = Time.time + 1.0f;
                    PlayProceduralSound(SoundType.Heartbeat);
                }
            }
            else if (decadeTimer <= 60f)
            {
                // Warning Amber
                hudTimerText.text = $"<color=#FFD54F><b>⏳ {timeStr}</b></color>";
                if (timerTransform != null) timerTransform.anchoredPosition = timerBaseAnchoredPos;
            }
            else
            {
                // Normal Cyan
                hudTimerText.text = $"<color=#80D8FF><b>⏳ {timeStr}</b></color>";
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
                hudSpiritText.text = $"<color=#FF1744><b>SPIRIT: {currentSpirit:F0}% (CRITICAL)</b></color>";
            else
                hudSpiritText.text = $"<color=#A7FFEB>SPIRIT: {currentSpirit:F0}%</color>";
        }
    }

    // =========================================================================
    // SCENE & DYNAMIC UI CONSTRUCTION
    // =========================================================================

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

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsExcludedScene(scene.name))
        {
            if (hudContainer != null) hudContainer.SetActive(false);
            CloseAllModals();
            return;
        }

        // Defensively restore time and decade state whenever we return to a
        // game scene.  Mini-game managers (CarGame, Sea, Platformer, etc.) may
        // have set Time.timeScale = 0 on game-over without restoring it before
        // the scene transition, which would freeze the decade timer permanently.
        if (!isGameOver)
        {
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            if (!isDecadeRunning)     isDecadeRunning = true;
        }

        if (hudContainer != null) hudContainer.SetActive(true);
        if (timerTransform != null) timerTransform.gameObject.SetActive(true);
        RefreshSceneMoneyUI();
    }

    public void RefreshSceneMoneyUI()
    {
        string activeScene = SceneManager.GetActiveScene().name;
        if (IsExcludedScene(activeScene)) return;

        // 1. MoneyUI components
        MoneyUI[] moneyUIs = FindObjectsOfType<MoneyUI>(true);
        for (int i = 0; i < moneyUIs.Length; i++)
        {
            if (moneyUIs[i] != null) moneyUIs[i].UpdateDisplay(currentMoney);
        }

        // 2. TextMeshProUGUI elements named Money / Money (1)
        TextMeshProUGUI[] tmps = FindObjectsOfType<TextMeshProUGUI>(true);
        bool hasHeaderLabel = false;
        for (int i = 0; i < tmps.Length; i++)
        {
            if (tmps[i] != null && tmps[i].gameObject.name.Trim().ToLowerInvariant() == "money (1)")
            {
                hasHeaderLabel = true;
                break;
            }
        }

        for (int i = 0; i < tmps.Length; i++)
        {
            if (tmps[i] == null) continue;
            string objName = tmps[i].gameObject.name.Trim().ToLowerInvariant();

            if (objName == "money")
            {
                tmps[i].enableAutoSizing = true;
                tmps[i].fontSizeMin = 18f;
                tmps[i].fontSizeMax = 36f;
                tmps[i].text = hasHeaderLabel ? $"{currencySymbol}{currentMoney:N0}" : $"Money: {currencySymbol}{currentMoney:N0}";
            }
            else if (objName == "money (1)")
            {
                tmps[i].enableAutoSizing = true;
                tmps[i].fontSizeMin = 18f;
                tmps[i].fontSizeMax = 36f;
                tmps[i].text = "Balance:";
            }
        }
    }

    private void BuildPersistentUI()
    {
        if (persistentHUDCanvas != null) return;

        // Overlay Canvas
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

        // Ensure EventSystem exists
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

        // Age Text (Left)
        GameObject ageGO = new GameObject("AgeText");
        ageGO.transform.SetParent(hudContainer.transform, false);
        RectTransform ageRect = ageGO.AddComponent<RectTransform>();
        ageRect.anchorMin = new Vector2(0f, 0f);
        ageRect.anchorMax = new Vector2(0.25f, 1f);
        ageRect.offsetMin = new Vector2(25, 0);
        ageRect.offsetMax = Vector2.zero;
        hudAgeText = ageGO.AddComponent<TextMeshProUGUI>();
        hudAgeText.fontSize = 20;
        hudAgeText.alignment = TextAlignmentOptions.MidlineLeft;
        hudAgeText.color = Color.white;

        // Timer Text (Center)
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

        // Money Text (Right-Center)
        GameObject moneyGO = new GameObject("MoneyHUDText");
        moneyGO.transform.SetParent(hudContainer.transform, false);
        RectTransform moneyRect = moneyGO.AddComponent<RectTransform>();
        moneyRect.anchorMin = new Vector2(0.68f, 0f);
        moneyRect.anchorMax = new Vector2(0.84f, 1f);
        hudMoneyText = moneyGO.AddComponent<TextMeshProUGUI>();
        hudMoneyText.fontSize = 20;
        hudMoneyText.alignment = TextAlignmentOptions.MidlineRight;
        hudMoneyText.color = new Color(0.4f, 0.95f, 0.6f);

        // Spirit Text (Far Right)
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

        // 2. Job Clock-In Banner (Drop down below HUD)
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

        // 3. Therapist Modal
        BuildTherapistModal(canvasGO.transform);

        // 4. Low Funds Alert Banner
        BuildLowFundsBanner(canvasGO.transform);

        // 5. Decade Transition Modal
        BuildDecadeTransitionModal(canvasGO.transform);

        // 6. Retirement Modal
        BuildRetirementModal(canvasGO.transform);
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

    // Main Modal Box (Slightly wider to accommodate the longer button comfortably)
    GameObject box = new GameObject("TherapistBox");
    box.transform.SetParent(therapistModal.transform, false);
    RectTransform boxRect = box.AddComponent<RectTransform>();
    boxRect.anchorMin = new Vector2(0.5f, 0.5f);
    boxRect.anchorMax = new Vector2(0.5f, 0.5f);
    boxRect.pivot = new Vector2(0.5f, 0.5f);
    boxRect.sizeDelta = new Vector2(660, 340);

    therapistBgImage = box.AddComponent<Image>();
    therapistBgImage.color = new Color(0.14f, 0.14f, 0.18f, 1f);

    // Text Area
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

    // Button Container Setup
    GameObject btnContainer = new GameObject("Buttons");
    btnContainer.transform.SetParent(box.transform, false);
    RectTransform bRect = btnContainer.AddComponent<RectTransform>();
    bRect.anchorMin = new Vector2(0f, 0f);
    bRect.anchorMax = new Vector2(1f, 0.32f);
    bRect.offsetMin = new Vector2(20, 15);
    bRect.offsetMax = new Vector2(-20, -5);

    HorizontalLayoutGroup hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
    hlg.spacing = 20;
    hlg.childControlWidth = false; // Prevents Unity from forcing buttons to span the whole width
    hlg.childControlHeight = true;
    hlg.childForceExpandWidth = false;
    hlg.childForceExpandHeight = false;
    hlg.childAlignment = TextAnchor.MiddleCenter; // Centers the button group nicely

    // Create buttons
    Button payBtn = CreateButton(btnContainer.transform, "Pay 300 AU (Therapy)", new Color(0.1f, 0.55f, 0.3f), PayTherapist);
    Button dismissBtn = CreateButton(btnContainer.transform, "Endure & Dismiss", new Color(0.35f, 0.35f, 0.4f), DismissTherapist);

    // Give each button a fixed layout size so they look professional and balanced
    LayoutElement payLe = payBtn.gameObject.AddComponent<LayoutElement>();
    payLe.preferredWidth = 210; // Wider to fit text comfortably without wrapping
    payLe.preferredHeight = 42;

    LayoutElement dismissLe = dismissBtn.gameObject.AddComponent<LayoutElement>();
    dismissLe.preferredWidth = 170;
    dismissLe.preferredHeight = 42;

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

    // Text Area (Gives plenty of padding so text doesn't touch edges)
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
    txt.text = "<color=#FF5252><b>⚠️ LOW FUNDS WARNING (Balance < 50 AU)</b></color>\n\n" +
               "Your cash is critically low! If you maintain a good credit score and can repay across future iterations, " +
               "you can visit the Bank to avail a <b>Personal Loan</b>.";

    // Button Container Setup
    GameObject btnContainer = new GameObject("Buttons");
    btnContainer.transform.SetParent(lowFundsBanner.transform, false);
    RectTransform bRect = btnContainer.AddComponent<RectTransform>();
    bRect.anchorMin = new Vector2(0f, 0f);
    bRect.anchorMax = new Vector2(1f, 0.32f);
    bRect.offsetMin = new Vector2(20, 15);
    bRect.offsetMax = new Vector2(-20, -5);

    HorizontalLayoutGroup hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
    hlg.spacing = 20;
    hlg.childControlWidth = false; // Prevents Unity from forcing buttons to fill the container width
    hlg.childControlHeight = true;
    hlg.childForceExpandWidth = false;
    hlg.childForceExpandHeight = false;
    hlg.childAlignment = TextAnchor.MiddleCenter; // Centers the buttons nicely as a group

    // Create buttons
    Button bankBtn = CreateButton(btnContainer.transform, "Visit Bank", new Color(0.15f, 0.45f, 0.7f), OpenBankSceneFromAlert);
    Button dismissBtn = CreateButton(btnContainer.transform, "Dismiss", new Color(0.35f, 0.35f, 0.4f), DismissLowFundsAlert);

    // Give each button fixed, professional dimensions via LayoutElement
    LayoutElement bankLe = bankBtn.gameObject.AddComponent<LayoutElement>();
    bankLe.preferredWidth = 160;
    bankLe.preferredHeight = 42;

    LayoutElement dismissLe = dismissBtn.gameObject.AddComponent<LayoutElement>();
    dismissLe.preferredWidth = 120;
    dismissLe.preferredHeight = 42;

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

        // Semi-transparent dark backdrop
        Image backdrop = decadeTransitionModal.AddComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.85f);

        // Main Modal Box — fixed size, centred
        GameObject box = new GameObject("DecadeBox");
        box.transform.SetParent(decadeTransitionModal.transform, false);
        RectTransform boxRect = box.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot    = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(760, 500);
        decadeTransitionBgImage = box.AddComponent<Image>();
        decadeTransitionBgImage.color = new Color(0.10f, 0.12f, 0.16f, 1f);

        // ---- Text area: top 78% of the box ----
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
        decadeTransitionText.overflowMode = TextOverflowModes.Truncate;

        // ---- Button: bottom 18% of the box, horizontally centred ----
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
        ColorBlock cb = nextDecadeBtn.colors;
        cb.normalColor      = new Color(0.15f, 0.65f, 0.35f);
        cb.highlightedColor = new Color(0.20f, 0.80f, 0.45f);
        cb.pressedColor     = new Color(0.10f, 0.50f, 0.25f);
        nextDecadeBtn.colors = cb;
        nextDecadeBtn.onClick.AddListener(BeginNextDecade);

        GameObject btnLbl = new GameObject("Label");
        btnLbl.transform.SetParent(btnGO.transform, false);
        RectTransform lblRect = btnLbl.AddComponent<RectTransform>();
        lblRect.anchorMin = Vector2.zero;
        lblRect.anchorMax = Vector2.one;
        lblRect.offsetMin = Vector2.zero;
        lblRect.offsetMax = Vector2.zero;
        TextMeshProUGUI btnTxt = btnLbl.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "<b>Begin Next Decade (10 Mins)</b>";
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

        // --- Box ---
        GameObject box = new GameObject("RetirementBox");
        box.transform.SetParent(retirementModal.transform, false);
        RectTransform boxRect = box.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.pivot = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(800, 560);
        retirementBgImage = box.AddComponent<Image>();
        retirementBgImage.color = new Color(0.10f, 0.11f, 0.15f, 1f);

        // --- Text area: top 80% ---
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

        // --- Button: bottom 16%, centred ---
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
        ColorBlock cb = restartBtn.colors;
        cb.normalColor      = new Color(0.2f,  0.6f,  0.85f);
        cb.highlightedColor = new Color(0.3f,  0.75f, 1.0f);
        cb.pressedColor     = new Color(0.15f, 0.45f, 0.65f);
        restartBtn.colors = cb;
        restartBtn.onClick.AddListener(ResetLifeStats);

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
        txt.fontSize = 18;
        txt.text = $"<b>{label}</b>";
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;

        return btn;
    }

    // =========================================================================
    // PROCEDURAL AUDIO SYNTHESIZER
    // =========================================================================

    public enum SoundType { Click, CashDing, Chime, Tick, Heartbeat, ErrorBuzzer, DecadeFanfare }

    private void InitializeAudio()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D Sound
    }

    public void PlayProceduralSound(SoundType type)
    {
        if (audioSource == null) return;

        AudioClip clip = GenerateSoundClip(type);
        if (clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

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
