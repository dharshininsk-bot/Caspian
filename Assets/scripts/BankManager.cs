using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Bank Manager script for Caspian.
/// 
/// Key Updates:
/// 1. Replaced all emoji/box glyphs with clean text "AU" for currency (e.g. AU 50,000).
/// 2. Loan terms of 10, 20, or 30 years mapped to 1, 2, or 3 game cycles with split cycle installments.
/// 3. Enforces a single active loan limit at a time.
/// 4. Disables the Loan button permanently if the player's credit score drops below 50.
/// 5. Syncs Status & Recents table persistently with MoneyManager across scene loads, tracking active loan status,
///    remaining cycles, credit score changes, and installment payment history.
/// </summary>
public class BankManager : MonoBehaviour
{
    public enum ProductType { FD = 0, Loan = 1, EmergencyFund = 2 }

    [Header("Current Selected Product")]
    public ProductType currentProduct = ProductType.FD;

    [Header("Canvases / Panels")]
    public GameObject bankMainPanel;
    public GameObject statusTablePanel; // "Status table and new application"
    public GameObject applicationPanel;   // "Application"

    [Header("Optional Explicit Button References (Auto-Wired if Null)")]
    public Button mainLoanButton;
    public Button statusCreateNewButton;
    public Button applicationConfirmButton;

    [Header("Dashboard UI (Text Mesh Pro)")]
    public TextMeshProUGUI creditScoreText;
    public TextMeshProUGUI ageText;
    public TextMeshProUGUI netWorthText;
    public TextMeshProUGUI bankBalanceText;

    [Header("Status Table UI")]
    public TextMeshProUGUI definitionText;
    public TextMeshProUGUI recentsAndStatusText; // Formatted ledger / table

    [Header("Application UI & Inputs")]
    public TextMeshProUGUI applicationHeaderLabel; // Sits ABOVE input field
    public TMP_InputField amountInputField;       // Sits in the MIDDLE
    public TextMeshProUGUI dynamicCalculationText; // Sits BELOW input field

    [Header("Player Financial Stats")]
    public int creditScore = 780;
    public int age = 25;
    public float netWorth = 50f;
    public float bankBalance = 50f;

    [Header("Duration Selection (0 = 10 yrs, 1 = 20 yrs, 2 = 30 yrs)")]
    public int selectedDurationIndex = 0; // Default to 10 yrs

    [Header("Currency Symbol")]
    public string currencySymbol = "AU";

    // Transaction Record
    [System.Serializable]
    public class BankTransaction
    {
        public ProductType product;
        public float amount;
        public int durationYears;
        public float interestRate;
        public float calculatedValue; // Maturity, Cycle Installment, or Coverage
        public string status;
        public string details;
        public string timestamp;

        public BankTransaction(ProductType prod, float amt, int tenure, float rate, float calcVal, string stat, string det = "", string time = "Just Now")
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

    // Transaction History Lists
    private List<BankTransaction> fdHistory = new List<BankTransaction>();
    private List<BankTransaction> loanHistory = new List<BankTransaction>();
    private List<BankTransaction> emergencyHistory = new List<BankTransaction>();

    // Baseline values for products
    private float activeFdAmount = 0f;
    private float activeLoanAmount = 0f;
    private float activeEmergencyAmount = 0f;
    private const float MonthlyEssentialExpenses = 50f;

    // Transient UI message for transaction feedback
    private string transactionFeedbackMessage = "";
    private Coroutine clearFeedbackCoroutine;

    void Awake()
    {
        InitializeSampleHistory();
        RemoveDurationButtons();
    }

    private void OnEnable()
    {
        MoneyManager.OnMoneyChanged += HandleCentralMoneyChanged;
        MoneyManager.OnCreditScoreChanged += HandleCentralCreditScoreChanged;
        MoneyManager.OnLoanStateUpdated += HandleCentralLoanStateUpdated;
        MoneyManager.OnAgeChanged += HandleCentralAgeChanged;
        MoneyManager.OnDecadeChanged += HandleCentralDecadeChanged;
    }

    private void OnDisable()
    {
        MoneyManager.OnMoneyChanged -= HandleCentralMoneyChanged;
        MoneyManager.OnCreditScoreChanged -= HandleCentralCreditScoreChanged;
        MoneyManager.OnLoanStateUpdated -= HandleCentralLoanStateUpdated;
        MoneyManager.OnAgeChanged -= HandleCentralAgeChanged;
        MoneyManager.OnDecadeChanged -= HandleCentralDecadeChanged;
    }

    private void HandleCentralMoneyChanged(float newMoney)
    {
        bankBalance = newMoney;
        UpdateDashboardUI();
    }

    private void HandleCentralCreditScoreChanged(int newCreditScore)
    {
        creditScore = newCreditScore;
        UpdateDashboardUI();
        UpdateLoanButtonAvailability();
    }

    private void HandleCentralAgeChanged(int newAge)
    {
        age = newAge;
        LoadPersistentDataFromMoneyManager();
        UpdateDashboardUI();
        if (statusTablePanel != null && statusTablePanel.activeSelf)
        {
            UpdateStatusTableContent();
        }
    }

    private void HandleCentralDecadeChanged(int newDecade)
    {
        LoadPersistentDataFromMoneyManager();
        UpdateDashboardUI();
        if (statusTablePanel != null && statusTablePanel.activeSelf)
        {
            UpdateStatusTableContent();
        }
    }

    private void HandleCentralLoanStateUpdated()
    {
        LoadPersistentDataFromMoneyManager();
        UpdateDashboardUI();
        UpdateLoanButtonAvailability();
        if (statusTablePanel != null && statusTablePanel.activeSelf)
        {
            UpdateStatusTableContent();
        }
    }

    void Start()
    {
        LoadPersistentDataFromMoneyManager();
        RemoveDurationButtons();
        AutoWireSceneButtons();
        SetupTMPLinkHandler();
        ConfigureHeaderLayout();

        ShowBankMain();
        UpdateDashboardUI();
        UpdateLoanButtonAvailability();

        if (amountInputField != null)
        {
            amountInputField.onValueChanged.AddListener(OnInputAmountChanged);
        }
    }

    void Update()
    {
        UpdateDashboardUI();
        UpdateLoanButtonAvailability();
    }

    // =========================================================================
    // PERSISTENCE SYNC WITH MONEYMANAGER
    // =========================================================================

    private void LoadPersistentDataFromMoneyManager()
    {
        if (MoneyManager.Instance == null) return;

        MoneyManager.Instance.CheckAndRefreshMaturedInvestments();

        bankBalance = MoneyManager.Instance.CurrentMoney;
        age = MoneyManager.Instance.CurrentAge;
        creditScore = MoneyManager.Instance.CurrentCreditScore;
        activeLoanAmount = MoneyManager.Instance.HasActiveLoan ? MoneyManager.Instance.ActiveLoanRemainingBalance : 0f;

        if (MoneyManager.Instance.HasSavedBankData)
        {
            activeFdAmount = MoneyManager.Instance.SavedActiveFdAmount;
            activeEmergencyAmount = MoneyManager.Instance.SavedActiveEmergencyAmount;

            fdHistory.Clear();
            foreach (var r in MoneyManager.Instance.SavedFdHistory)
            {
                fdHistory.Add(new BankTransaction((ProductType)r.product, r.amount, r.durationYears, r.interestRate, r.calculatedValue, r.status, r.details, r.timestamp));
            }

            loanHistory.Clear();
            foreach (var r in MoneyManager.Instance.SavedLoanHistory)
            {
                loanHistory.Add(new BankTransaction((ProductType)r.product, r.amount, r.durationYears, r.interestRate, r.calculatedValue, r.status, r.details, r.timestamp));
            }

            emergencyHistory.Clear();
            foreach (var r in MoneyManager.Instance.SavedEmergencyHistory)
            {
                emergencyHistory.Add(new BankTransaction((ProductType)r.product, r.amount, r.durationYears, r.interestRate, r.calculatedValue, r.status, r.details, r.timestamp));
            }

            CheckAndRefreshFdMaturity();
        }
    }

    public void CheckAndRefreshFdMaturity()
    {
        int currentAge = MoneyManager.Instance != null ? MoneyManager.Instance.CurrentAge : age;
        bool anyChanged = false;
        float recalculatedActiveFd = 0f;

        for (int i = 0; i < fdHistory.Count; i++)
        {
            var tx = fdHistory[i];
            if (tx.product == ProductType.FD)
            {
                if (tx.status == "ACTIVE")
                {
                    int startAge = ExtractAgeFromTimestamp(tx.timestamp);
                    if (startAge > 0 && currentAge >= startAge + tx.durationYears)
                    {
                        tx.status = "MATURED";
                        tx.details = $"Matured at Age {startAge + tx.durationYears}";
                        anyChanged = true;
                    }
                    else
                    {
                        recalculatedActiveFd += tx.amount;
                    }
                }
            }
        }

        activeFdAmount = recalculatedActiveFd;

        if (anyChanged)
        {
            SavePersistentDataToMoneyManager();
        }
    }

    private int ExtractAgeFromTimestamp(string timestamp)
    {
        if (string.IsNullOrEmpty(timestamp)) return -1;
        string digits = "";
        for (int i = 0; i < timestamp.Length; i++)
        {
            if (char.IsDigit(timestamp[i]))
            {
                digits += timestamp[i];
            }
        }
        if (!string.IsNullOrEmpty(digits) && int.TryParse(digits, out int parsedAge))
        {
            return parsedAge;
        }
        return -1;
    }

    private void SavePersistentDataToMoneyManager()
    {
        if (MoneyManager.Instance == null) return;

        List<MoneyManager.BankRecord> fdRecs = new List<MoneyManager.BankRecord>();
        foreach (var tx in fdHistory)
            fdRecs.Add(new MoneyManager.BankRecord((int)tx.product, tx.amount, tx.durationYears, tx.interestRate, tx.calculatedValue, tx.status, tx.details, tx.timestamp));

        List<MoneyManager.BankRecord> loanRecs = new List<MoneyManager.BankRecord>();
        foreach (var tx in loanHistory)
            loanRecs.Add(new MoneyManager.BankRecord((int)tx.product, tx.amount, tx.durationYears, tx.interestRate, tx.calculatedValue, tx.status, tx.details, tx.timestamp));

        List<MoneyManager.BankRecord> emgRecs = new List<MoneyManager.BankRecord>();
        foreach (var tx in emergencyHistory)
            emgRecs.Add(new MoneyManager.BankRecord((int)tx.product, tx.amount, tx.durationYears, tx.interestRate, tx.calculatedValue, tx.status, tx.details, tx.timestamp));

        MoneyManager.Instance.SaveBankState(fdRecs, loanRecs, emgRecs, activeFdAmount, activeEmergencyAmount);
    }

    // =========================================================================
    // INITIALIZATION & CLEANUP
    // =========================================================================

    private void InitializeSampleHistory()
    {
        fdHistory.Clear();
        loanHistory.Clear();
        emergencyHistory.Clear();
    }

    private void ConfigureHeaderLayout()
    {
        if (applicationHeaderLabel != null)
        {
            applicationHeaderLabel.enableWordWrapping = true;
            applicationHeaderLabel.overflowMode = TextOverflowModes.Overflow;
            RectTransform rt = applicationHeaderLabel.rectTransform;
            if (rt.sizeDelta.y < 110f)
            {
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, 110f);
            }
        }
    }

    [ContextMenu("Remove Old Duration Buttons")]
    public void RemoveDurationButtons()
    {
        if (applicationPanel != null)
        {
            Transform existing = applicationPanel.transform.Find("DurationSelectorContainer");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }
        }
    }

    // =========================================================================
    // LOAN BUTTON RESTRICTIONS (CREDIT SCORE < 50 & ACTIVE LOAN CHECK)
    // =========================================================================

    public void UpdateLoanButtonAvailability()
    {
        bool isBarred = MoneyManager.Instance != null
            ? MoneyManager.Instance.IsPermanentlyBarredFromLoans
            : (creditScore < 50);

        bool hasActiveLoan = MoneyManager.Instance != null
            ? MoneyManager.Instance.HasActiveLoan
            : (activeLoanAmount > 0f);

        // 1. Main Bank Panel Loan Button: Permanently disabled if credit score < 50
        if (mainLoanButton == null && bankMainPanel != null)
        {
            mainLoanButton = FindButtonByName(bankMainPanel, "Loan");
        }

        if (mainLoanButton != null)
        {
            mainLoanButton.interactable = !isBarred;
            TextMeshProUGUI btnText = mainLoanButton.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null && isBarred)
            {
                btnText.text = "Loan (Locked: Credit < 50)";
            }
        }

        // 2. Status Table "Create New / Apply" Button when viewing Loan tab
        if (statusCreateNewButton == null && statusTablePanel != null)
        {
            statusCreateNewButton = FindButtonByName(statusTablePanel, "Create New", "Apply");
        }

        if (statusCreateNewButton != null)
        {
            if (currentProduct == ProductType.Loan)
            {
                statusCreateNewButton.interactable = !isBarred && !hasActiveLoan;
            }
            else
            {
                statusCreateNewButton.interactable = true;
            }
        }

        // 3. Application Screen Confirm Button when viewing Loan tab
        if (applicationConfirmButton == null && applicationPanel != null)
        {
            applicationConfirmButton = FindButtonByName(applicationPanel, "Create New", "Apply");
        }

        if (applicationConfirmButton != null)
        {
            if (currentProduct == ProductType.Loan)
            {
                applicationConfirmButton.interactable = !isBarred && !hasActiveLoan;
            }
            else
            {
                applicationConfirmButton.interactable = true;
            }
        }
    }

    // =========================================================================
    // NAVIGATION METHODS
    // =========================================================================

    public void ShowBankMain()
    {
        if (bankMainPanel != null) bankMainPanel.SetActive(true);
        if (statusTablePanel != null) statusTablePanel.SetActive(false);
        if (applicationPanel != null) applicationPanel.SetActive(false);

        transactionFeedbackMessage = "";
        UpdateDashboardUI();
        UpdateLoanButtonAvailability();
    }

    public void OpenStatusTable(int productIndex)
    {
        currentProduct = (ProductType)productIndex;

        // Prevent opening Loan section if permanently barred due to credit score < 50
        if (currentProduct == ProductType.Loan && MoneyManager.Instance != null && MoneyManager.Instance.IsPermanentlyBarredFromLoans)
        {
            UpdateLoanButtonAvailability();
            return;
        }

        // Default duration index per product (0 = 10 yrs, 1 = 20 yrs, 2 = 30 yrs)
        if (currentProduct == ProductType.FD) selectedDurationIndex = 0; // 10 years
        else if (currentProduct == ProductType.Loan) selectedDurationIndex = 0; // 10 years (1 cycle)
        else selectedDurationIndex = 1; // 2 months

        if (bankMainPanel != null) bankMainPanel.SetActive(false);
        if (statusTablePanel != null) statusTablePanel.SetActive(true);
        if (applicationPanel != null) applicationPanel.SetActive(false);

        transactionFeedbackMessage = "";
        LoadPersistentDataFromMoneyManager();
        UpdateStatusTableContent();
        UpdateLoanButtonAvailability();
    }

    public void OpenApplicationScreen()
    {
        if (currentProduct == ProductType.Loan)
        {
            bool isBarred = MoneyManager.Instance != null && MoneyManager.Instance.IsPermanentlyBarredFromLoans;
            bool hasLoan = MoneyManager.Instance != null && MoneyManager.Instance.HasActiveLoan;

            if (isBarred || hasLoan)
            {
                UpdateStatusTableContent();
                UpdateLoanButtonAvailability();
                return;
            }
        }

        if (statusTablePanel != null) statusTablePanel.SetActive(false);
        if (applicationPanel != null) applicationPanel.SetActive(true);

        RemoveDurationButtons();
        ConfigureHeaderLayout();
        transactionFeedbackMessage = "";

        if (amountInputField != null)
        {
            switch (currentProduct)
            {
                case ProductType.FD:
                    amountInputField.text = activeFdAmount > 0 ? activeFdAmount.ToString("F0") : "100";
                    break;
                case ProductType.Loan:
                    amountInputField.text = "500";
                    break;
                case ProductType.EmergencyFund:
                    amountInputField.text = activeEmergencyAmount > 0 ? activeEmergencyAmount.ToString("F0") : "50";
                    break;
            }
        }

        UpdateDynamicCalculations();
        UpdateLoanButtonAvailability();
    }

    public void BackFromApplication()
    {
        if (applicationPanel != null) applicationPanel.SetActive(false);
        if (statusTablePanel != null) statusTablePanel.SetActive(true);

        transactionFeedbackMessage = "";
        LoadPersistentDataFromMoneyManager();
        UpdateStatusTableContent();
        UpdateLoanButtonAvailability();
    }

    // =========================================================================
    // DURATION / CHECKBOX SELECTION
    // =========================================================================

    public void SelectDuration(int index)
    {
        selectedDurationIndex = Mathf.Clamp(index, 0, 2);

        if (currentProduct == ProductType.EmergencyFund && amountInputField != null)
        {
            if (selectedDurationIndex == 0) amountInputField.text = "50";
            else if (selectedDurationIndex == 1) amountInputField.text = "100";
            else if (selectedDurationIndex == 2) amountInputField.text = "150";
        }

        transactionFeedbackMessage = "";
        UpdateDynamicCalculations();
    }

    // =========================================================================
    // UI UPDATERS
    // =========================================================================

    public void UpdateDashboardUI()
    {
        if (MoneyManager.Instance != null)
        {
            bankBalance = MoneyManager.Instance.CurrentMoney;
            age = MoneyManager.Instance.CurrentAge;
            creditScore = MoneyManager.Instance.CurrentCreditScore;
            activeLoanAmount = MoneyManager.Instance.HasActiveLoan ? MoneyManager.Instance.ActiveLoanRemainingBalance : 0f;
            activeFdAmount = MoneyManager.Instance.SavedActiveFdAmount;
        }

        netWorth = bankBalance + activeFdAmount + activeEmergencyAmount - activeLoanAmount;

        if (creditScoreText != null)
        {
            creditScoreText.text = creditScore < 50
                ? $"<color=#FF1744><b>{creditScore} (BARRED)</b></color>"
                : creditScore.ToString();
        }
        if (ageText != null) ageText.text = age.ToString();
        if (netWorthText != null) netWorthText.text = FormatMoney(netWorth);
        if (bankBalanceText != null) bankBalanceText.text = FormatMoney(bankBalance);
    }

    public void UpdateStatusTableContent()
    {
        LoadPersistentDataFromMoneyManager();
        CheckAndRefreshFdMaturity();

        // 1. Definition Text
        if (definitionText != null)
        {
            switch (currentProduct)
            {
                case ProductType.FD:
                    definitionText.text =
                        "<size=115%><b><color=#FFE082>What is a Fixed Deposit (FD)?</color></b></size>\n" +
                        "<color=#E0F2F1>A Fixed Deposit locks your money away for a chosen tenure at a guaranteed interest rate. Your funds grow safely and predictably without market risk.</color>";
                    break;

                case ProductType.Loan:
                    definitionText.text =
                        "<size=115%><b><color=#FFE082>What is a Personal Loan?</color></b></size>\n" +
                        "<color=#E0F2F1>Provides immediate capital repaid across game cycles (10 yrs = 1 cycle, 20 yrs = 2 cycles, 30 yrs = 3 cycles). Only one active loan is allowed at a time. Missing a cycle payment causes Game Over.</color>";
                    break;

                case ProductType.EmergencyFund:
                    definitionText.text =
                        "<size=115%><b><color=#FFE082>What is an Emergency Fund?</color></b></size>\n" +
                        "<color=#E0F2F1>An Emergency Fund is cash set aside strictly for unforeseen life events, medical emergencies, or job transitions. Financial planners advise maintaining 3–6 months of living expenses.</color>";
                    break;
            }
        }

        // 2. Status & Recents Table
        if (recentsAndStatusText != null)
        {
            switch (currentProduct)
            {
                case ProductType.FD:
                    string fdTable =
                        "<b><size=115%><color=#FFF9C4>RECENT FD TRANSACTIONS & STATUS TABLE</color></size></b>\n" +
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n" +
                        "<b><color=#E0F2F1>Product Type</color></b>       │ <b><color=#E0F2F1>Principal</color></b>     │ <b><color=#E0F2F1>Tenure</color></b>    │ <b><color=#E0F2F1>Maturity Value</color></b> │ <b><color=#E0F2F1>Status</color></b>\n" +
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n";

                    if (fdHistory.Count == 0)
                    {
                        fdTable += "<i><color=#B0BEC5>No deposits recorded yet. Apply below to start earning guaranteed interest!</color></i>\n";
                    }
                    else
                    {
                        foreach (var tx in fdHistory)
                        {
                            string statusColor = tx.status == "ACTIVE" ? "#00E676" : (tx.status == "MATURED" ? "#80D8FF" : "#4FC3F7");
                            fdTable += $"Fixed Deposit      │ {FormatMoney(tx.amount),-10} │ {tx.durationYears} Years   │ {FormatMoney(tx.calculatedValue),-14} │ <color={statusColor}><b>{tx.status}</b></color>\n";
                        }
                    }

                    fdTable +=
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n" +
                        $"<color=#B2DFDB><i>Total Active Deposits: {FormatMoney(activeFdAmount)}  |  Guaranteed Simple Interest</i></color>";
                    recentsAndStatusText.text = fdTable;
                    break;

                case ProductType.Loan:
                    bool hasLoan = MoneyManager.Instance != null && MoneyManager.Instance.HasActiveLoan;
                    bool isBarred = MoneyManager.Instance != null && MoneyManager.Instance.IsPermanentlyBarredFromLoans;

                    string activeLoanHeader = "";
                    if (isBarred)
                    {
                        activeLoanHeader = $"<color=#FF1744><b>⛔ LOAN ACCESS PERMANENTLY REVOKED (Credit Score: {creditScore} < 50)</b></color>\n";
                    }
                    else if (hasLoan)
                    {
                        float remBal = MoneyManager.Instance.ActiveLoanRemainingBalance;
                        float instAmt = MoneyManager.Instance.CurrentInstallmentAmount;
                        int remCyc = MoneyManager.Instance.LoanCyclesRemaining;
                        int totCyc = MoneyManager.Instance.LoanTotalCycles;
                        string paidFlag = MoneyManager.Instance.HasPaidInstallmentThisCycle ? "<color=#00E676>PAID THIS CYCLE</color>" : "<color=#FFD54F>DUE THIS CYCLE</color>";

                        activeLoanHeader =
                            $"<color=#FFB74D><b>ACTIVE LOAN:</b></color> Remaining Balance: <b>{FormatMoney(remBal)}</b>  |  " +
                            $"Installment: <b>{FormatMoney(instAmt)}/cycle</b>  |  " +
                            $"Remaining Cycles: <b>{remCyc}/{totCyc}</b> ({paidFlag})\n";
                    }
                    else
                    {
                        activeLoanHeader = $"<color=#69F0AE><b>ELIGIBLE FOR LOAN:</b></color> No active loan  |  Credit Score: <b>{creditScore}</b>\n";
                    }

                    string loanTable =
                        "<b><size=115%><color=#FFF9C4>LOAN STATUS, CREDIT LOG & PAYMENT HISTORY</color></size></b>\n" +
                        activeLoanHeader +
                        "<color=#80CBC4>───────────────────────────────────────────────────────────────────────</color>\n" +
                        "<b><color=#E0F2F1>Amount</color></b>      │ <b><color=#E0F2F1>Term</color></b>    │ <b><color=#E0F2F1>Installment/Bal</color></b> │ <b><color=#E0F2F1>Status</color></b>           │ <b><color=#E0F2F1>Details / Credit</color></b>\n" +
                        "<color=#80CBC4>───────────────────────────────────────────────────────────────────────</color>\n";

                    if (loanHistory.Count == 0)
                    {
                        loanTable += "<i><color=#B0BEC5>No loan records found. Apply below to request funding based on your credit score.</color></i>\n";
                    }
                    else
                    {
                        foreach (var tx in loanHistory)
                        {
                            string statusColor = "#FFB74D";
                            if (tx.status.Contains("PAID") || tx.status.Contains("FINAL")) statusColor = "#00E676";
                            else if (tx.status.Contains("DISMISSED") || tx.status.Contains("DEFAULT")) statusColor = "#FF5252";

                            int cycles = tx.durationYears <= 10 ? 1 : (tx.durationYears <= 20 ? 2 : 3);
                            string termLabel = $"{tx.durationYears}y/{cycles}c";
                            string detailStr = string.IsNullOrEmpty(tx.details) ? tx.timestamp : tx.details;

                            loanTable += $"{FormatMoney(tx.amount),-11} │ {termLabel,-7} │ {FormatMoney(tx.calculatedValue),-15} │ <color={statusColor}><b>{tx.status,-16}</b></color> │ {detailStr}\n";
                        }
                    }

                    loanTable +=
                        "<color=#80CBC4>───────────────────────────────────────────────────────────────────────</color>\n" +
                        $"<color=#B2DFDB><i>Remaining Loan Debt: {FormatMoney(activeLoanAmount)}  |  Credit Score: {creditScore}  |  Limit: 1 Active Loan</i></color>";
                    recentsAndStatusText.text = loanTable;
                    break;

                case ProductType.EmergencyFund:
                    string emgTable =
                        "<b><size=115%><color=#FFF9C4>EMERGENCY FUND STATUS TABLE</color></size></b>\n" +
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n" +
                        "<b><color=#E0F2F1>Target Savings</color></b>     │ <b><color=#E0F2F1>Current Saved</color></b> │ <b><color=#E0F2F1>Monthly Exp</color></b>│ <b><color=#E0F2F1>Coverage</color></b>        │ <b><color=#E0F2F1>Status</color></b>\n" +
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n";

                    if (emergencyHistory.Count == 0)
                    {
                        emgTable += "<i><color=#B0BEC5>No emergency reserves deposited yet. Save cash to protect against burnout & crises.</color></i>\n";
                    }
                    else
                    {
                        foreach (var tx in emergencyHistory)
                        {
                            emgTable += $"Emergency Fund     │ {FormatMoney(tx.amount),-10} │ {FormatMoney(MonthlyEssentialExpenses),-10} │ {tx.calculatedValue:F1} Months      │ <color=#00E676><b>{tx.status}</b></color>\n";
                        }
                    }

                    emgTable +=
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n" +
                        $"<color=#B2DFDB><i>Recommended Safety Net: At least 3 to 6 months essential expenses.</i></color>";
                    recentsAndStatusText.text = emgTable;
                    break;
            }
        }
    }

    public void OnInputAmountChanged(string val)
    {
        transactionFeedbackMessage = "";
        UpdateDynamicCalculations();
    }

    // =========================================================================
    // DYNAMIC CALCULATION & SEPARATED HEADING DISPLAY
    // =========================================================================

    public void UpdateDynamicCalculations()
    {
        if (MoneyManager.Instance != null)
        {
            bankBalance = MoneyManager.Instance.CurrentMoney;
            creditScore = MoneyManager.Instance.CurrentCreditScore;
        }

        float inputVal = 0f;
        if (amountInputField != null)
        {
            string clean = amountInputField.text.Replace("AU", "").Replace(",", "").Trim();
            float.TryParse(clean, out inputVal);
        }

        string balanceStatusLine = "";
        if (currentProduct == ProductType.FD || currentProduct == ProductType.EmergencyFund)
        {
            if (inputVal > bankBalance)
                balanceStatusLine = $"<color=#FF5252><b>Insufficient Balance! (Available: {FormatMoney(bankBalance)})</b></color>";
            else
                balanceStatusLine = $"<color=#A7FFEB>Available Bank Balance: {FormatMoney(bankBalance)}</color>";
        }
        else
        {
            balanceStatusLine = $"<color=#A7FFEB>Current Bank Balance: {FormatMoney(bankBalance)}  |  Credit Score: {creditScore}</color>";
        }

        if (!string.IsNullOrEmpty(transactionFeedbackMessage))
        {
            balanceStatusLine = transactionFeedbackMessage;
        }

        string checkedBox = "<color=#00E676><b>[X]</b></color>";
        string uncheck = "<color=#B0BEC5><b>[  ]</b></color>";

        switch (currentProduct)
        {
            case ProductType.FD:
                if (inputVal <= 0) inputVal = activeFdAmount > 0 ? activeFdAmount : 100f;

                if (applicationHeaderLabel != null)
                {
                    applicationHeaderLabel.text =
                        $"<size=125%><b><color=#FFFFFF>Open a Fixed Deposit</color></b></size>\n" +
                        $"<color=#E0F2F1>Choose how much money you want to lock away.</color>\n" +
                        $"<color=#FFE082><b>Deposit amount ({currencySymbol})</b></color>\n" +
                        $"{balanceStatusLine}";
                }

                int tenure = selectedDurationIndex == 0 ? 10 : (selectedDurationIndex == 1 ? 20 : 30);
                float rate = selectedDurationIndex == 0 ? 0.08f : (selectedDurationIndex == 1 ? 0.10f : 0.12f);
                float simpleInterest = inputVal * rate * tenure;
                float maturityVal = inputVal + simpleInterest;

                string fdCheck1 = selectedDurationIndex == 0 ? $"{checkedBox} <color=#FFFFFF><b>10 Years –  8.0% p.a. (Matures next decade)</b></color>" : $"{uncheck} <color=#E0E0E0>10 Years –  8.0% p.a.</color>";
                string fdCheck2 = selectedDurationIndex == 1 ? $"{checkedBox} <color=#FFFFFF><b>20 Years – 10.0% p.a. (Matures in 2 decades)</b></color>" : $"{uncheck} <color=#E0E0E0>20 Years – 10.0% p.a.</color>";
                string fdCheck3 = selectedDurationIndex == 2 ? $"{checkedBox} <color=#FFFFFF><b>30 Years – 12.0% p.a. (Matures at retirement)</b></color>" : $"{uncheck} <color=#E0E0E0>30 Years – 12.0% p.a.</color>";

                if (dynamicCalculationText != null)
                {
                    dynamicCalculationText.text =
                        $"<b><color=#FFF9C4>Duration (Click to Select)</color></b>\n" +
                        $"<link=\"0\">{fdCheck1}</link>\n" +
                        $"<link=\"1\">{fdCheck2}</link>\n" +
                        $"<link=\"2\">{fdCheck3}</link>\n\n" +
                        $"<b><color=#FFE082>You Invest</color></b>\n" +
                        $"<size=115%><color=#FFFFFF><b>{FormatMoney(inputVal)}</b></color></size>\n\n" +
                        $"<b><color=#80D8FF>You Receive at Maturity</color></b>\n" +
                        $"<size=145%><color=#69F0AE><b>{FormatMoney(maturityVal)}</b></color></size>  <color=#B9F6CA>(+{FormatMoney(simpleInterest)} profit)</color>";
                }
                break;

            case ProductType.Loan:
                if (inputVal <= 0) inputVal = 500f;

                if (applicationHeaderLabel != null)
                {
                    applicationHeaderLabel.text =
                        $"<size=125%><b><color=#FFFFFF>PERSONAL LOAN APPLICATION</color></b></size>\n" +
                        $"<color=#E0F2F1>10 yrs = 1 cycle | 20 yrs = 2 cycles | 30 yrs = 3 cycles (Max 1 active loan)</color>\n" +
                        $"<color=#FFE082><b>Loan amount ({currencySymbol})</b></color>\n" +
                        $"{balanceStatusLine}";
                }

                int loanYears = selectedDurationIndex == 0 ? 10 : (selectedDurationIndex == 1 ? 20 : 30);
                int totalCycles = selectedDurationIndex == 0 ? 1 : (selectedDurationIndex == 1 ? 2 : 3);
                float totalInterestRate = 0.10f * totalCycles; // 10% per cycle
                float totalRepayment = inputVal * (1f + totalInterestRate);
                float installmentPerCycle = totalRepayment / totalCycles;

                string lCheck1 = selectedDurationIndex == 0 ? $"{checkedBox} <color=#FFFFFF><b>10 Years (1 Cycle — Full repayment in 1 cycle)</b></color>" : $"{uncheck} <color=#E0E0E0>10 Years (1 Cycle)</color>";
                string lCheck2 = selectedDurationIndex == 1 ? $"{checkedBox} <color=#FFFFFF><b>20 Years (2 Cycles — 2 split installments)</b></color>" : $"{uncheck} <color=#E0E0E0>20 Years (2 Cycles)</color>";
                string lCheck3 = selectedDurationIndex == 2 ? $"{checkedBox} <color=#FFFFFF><b>30 Years (3 Cycles — 3 split installments)</b></color>" : $"{uncheck} <color=#E0E0E0>30 Years (3 Cycles)</color>";

                if (dynamicCalculationText != null)
                {
                    dynamicCalculationText.text =
                        $"<b><color=#FFF9C4>Repayment Term (Click to Select)</color></b>\n" +
                        $"<link=\"0\">{lCheck1}</link>\n" +
                        $"<link=\"1\">{lCheck2}</link>\n" +
                        $"<link=\"2\">{lCheck3}</link>\n\n" +
                        $"<b><color=#CFD8DC>Repayment Schedule</color></b>\n" +
                        $"<color=#FFFFFF><b>{totalCycles} Cycle(s) ({loanYears} Years)</b></color>\n\n" +
                        $"<b><color=#80D8FF>Installment Due Per Cycle</color></b>\n" +
                        $"<size=125%><color=#FFD54F><b>{FormatMoney(installmentPerCycle)}</b></color></size>\n\n" +
                        $"<b><color=#CFD8DC>Total Repayment (Principal + Interest)</color></b>\n" +
                        $"<size=120%><color=#FF8A80><b>{FormatMoney(totalRepayment)}</b></color></size>";
                }
                break;

            case ProductType.EmergencyFund:
                if (inputVal <= 0) inputVal = activeEmergencyAmount > 0 ? activeEmergencyAmount : 50f;

                if (applicationHeaderLabel != null)
                {
                    applicationHeaderLabel.text =
                        $"<size=125%><b><color=#FFFFFF>EMERGENCY FUND</color></b></size>\n" +
                        $"<color=#E0F2F1>Lock savings to secure your living expenses against unexpected events.</color>\n" +
                        $"<color=#FFE082><b>Deposit amount ({currencySymbol})</b></color>\n" +
                        $"{balanceStatusLine}";
                }

                float monthsCovered = inputVal / MonthlyEssentialExpenses;

                string eCheck1 = selectedDurationIndex == 0 ? $"{checkedBox} <color=#FFFFFF><b>1 Month  ({FormatMoney(50)})</b></color>" : $"{uncheck} <color=#E0E0E0>1 Month  ({FormatMoney(50)})</color>";
                string eCheck2 = selectedDurationIndex == 1 ? $"{checkedBox} <color=#FFFFFF><b>2 Months ({FormatMoney(100)})</b></color>" : $"{uncheck} <color=#E0E0E0>2 Months ({FormatMoney(100)})</color>";
                string eCheck3 = selectedDurationIndex == 2 ? $"{checkedBox} <color=#FFFFFF><b>3 Months ({FormatMoney(150)})</b></color>" : $"{uncheck} <color=#E0E0E0>3 Months ({FormatMoney(150)})</color>";

                if (dynamicCalculationText != null)
                {
                    dynamicCalculationText.text =
                        $"<b><color=#FFF9C4>Target Coverage (Click to Select)</color></b>\n" +
                        $"<link=\"0\">{eCheck1}</link>\n" +
                        $"<link=\"1\">{eCheck2}</link>\n" +
                        $"<link=\"2\">{eCheck3}</link>\n\n" +
                        $"<b><color=#80D8FF>Current emergency savings</color></b>\n" +
                        $"<size=125%><color=#69F0AE><b>{FormatMoney(inputVal)}</b></color></size>\n\n" +
                        $"<b><color=#FFE082>Monthly essential expenses</color></b>\n" +
                        $"<color=#FFFFFF><b>{FormatMoney(MonthlyEssentialExpenses)}</b></color>\n\n" +
                        $"<b><color=#80D8FF>Months covered</color></b>\n" +
                        $"<size=125%><color=#FFD54F><b>{monthsCovered:F1} months</b></color></size>  <color=#B9F6CA>(Recommended: 3–6 months)</color>";
                }
                break;
        }
    }

    // =========================================================================
    // CONFIRM TRANSACTION
    // =========================================================================

    public void ConfirmApplication()
    {
        float inputVal = 0f;
        if (amountInputField != null)
        {
            string clean = amountInputField.text.Replace("AU", "").Replace(",", "").Trim();
            float.TryParse(clean, out inputVal);
        }

        if (inputVal <= 0)
        {
            ShowFeedback("<color=#FF5252><b>Please enter a valid amount greater than 0!</b></color>");
            return;
        }

        switch (currentProduct)
        {
            case ProductType.FD:
                if (bankBalance >= inputVal)
                {
                    bankBalance -= inputVal;
                    activeFdAmount += inputVal;

                    int tenure = selectedDurationIndex == 0 ? 10 : (selectedDurationIndex == 1 ? 20 : 30);
                    float rate = selectedDurationIndex == 0 ? 0.08f : (selectedDurationIndex == 1 ? 0.10f : 0.12f);
                    float maturity = inputVal + (inputVal * rate * tenure);

                    if (MoneyManager.Instance != null)
                    {
                        MoneyManager.Instance.SpendMoney(inputVal);
                        MoneyManager.Instance.RegisterInvestment(inputVal, tenure, rate, maturity);
                        MoneyManager.Instance.ModifyCreditScore(15, "Opened Fixed Deposit");
                    }
                    else
                    {
                        creditScore += 15;
                    }

                    netWorth += (maturity - inputVal);
                    fdHistory.Insert(0, new BankTransaction(ProductType.FD, inputVal, tenure, rate * 100f, maturity, "ACTIVE", "", $"Age {age}"));
                    SavePersistentDataToMoneyManager();
                }
                else
                {
                    ShowFeedback($"<color=#FF1744><b>Insufficient Balance! You have {FormatMoney(bankBalance)} available.</b></color>");
                    return;
                }
                break;

            case ProductType.Loan:
                // Enforce Credit Score >= 50 rule
                if (MoneyManager.Instance != null && MoneyManager.Instance.IsPermanentlyBarredFromLoans)
                {
                    ShowFeedback("<color=#FF1744><b>Loan Denied: Your credit score is below 50. You are permanently barred from loans.</b></color>");
                    UpdateLoanButtonAvailability();
                    return;
                }

                // Enforce Single Active Loan rule
                if (MoneyManager.Instance != null && MoneyManager.Instance.HasActiveLoan)
                {
                    ShowFeedback("<color=#FF1744><b>Loan Denied: You already have an active loan! Repay it before taking another.</b></color>");
                    UpdateLoanButtonAvailability();
                    return;
                }

                int loanTenure = selectedDurationIndex == 0 ? 10 : (selectedDurationIndex == 1 ? 20 : 30);
                int totalCycles = selectedDurationIndex == 0 ? 1 : (selectedDurationIndex == 1 ? 2 : 3);
                float totalInterestRate = 0.10f * totalCycles;
                float totalRepay = inputVal * (1f + totalInterestRate);
                float installmentPerCycle = totalRepay / totalCycles;

                if (MoneyManager.Instance != null)
                {
                    bool registered = MoneyManager.Instance.RegisterLoan(inputVal, loanTenure, totalRepay);
                    if (!registered)
                    {
                        ShowFeedback("<color=#FF1744><b>Unable to register loan. Check active loans or credit score.</b></color>");
                        return;
                    }

                    MoneyManager.Instance.AddMoney(inputVal);
                    MoneyManager.Instance.ModifyCreditScore(5, "Loan approved & disbursed");
                    creditScore = MoneyManager.Instance.CurrentCreditScore;
                }
                else
                {
                    bankBalance += inputVal;
                    creditScore += 5;
                }

                activeLoanAmount = totalRepay;
                netWorth -= (totalRepay - inputVal);

                loanHistory.Insert(0, new BankTransaction(
                    ProductType.Loan,
                    inputVal,
                    loanTenure,
                    totalInterestRate * 100f,
                    installmentPerCycle,
                    "ACTIVE",
                    $"{totalCycles}/{totalCycles} cycles left | Credit: {creditScore}",
                    $"Age {age}"
                ));

                SavePersistentDataToMoneyManager();
                Debug.Log($"[Bank] Loan of {FormatMoney(inputVal)} disbursed for {loanTenure} years ({totalCycles} cycle(s), {FormatMoney(installmentPerCycle)}/cycle).");
                break;

            case ProductType.EmergencyFund:
                if (bankBalance >= inputVal)
                {
                    bankBalance -= inputVal;
                    activeEmergencyAmount += inputVal;
                    if (MoneyManager.Instance != null)
                    {
                        MoneyManager.Instance.SpendMoney(inputVal);
                        MoneyManager.Instance.ModifyCreditScore(15, "Funded Emergency Savings");
                    }
                    else
                    {
                        creditScore += 15;
                    }

                    float coverage = MonthlyEssentialExpenses > 0 ? (activeEmergencyAmount / MonthlyEssentialExpenses) : 1f;
                    netWorth += inputVal * 0.05f;

                    emergencyHistory.Insert(0, new BankTransaction(ProductType.EmergencyFund, inputVal, (int)coverage, 0f, coverage, "ON TRACK", "", $"Age {age}"));
                    SavePersistentDataToMoneyManager();
                }
                else
                {
                    ShowFeedback($"<color=#FF1744><b>Insufficient Balance! You have {FormatMoney(bankBalance)} available.</b></color>");
                    return;
                }
                break;
        }

        UpdateDashboardUI();
        UpdateLoanButtonAvailability();
        BackFromApplication();
    }

    private void ShowFeedback(string message)
    {
        transactionFeedbackMessage = message;
        UpdateDynamicCalculations();

        if (clearFeedbackCoroutine != null) StopCoroutine(clearFeedbackCoroutine);
        clearFeedbackCoroutine = StartCoroutine(ClearFeedbackAfterDelay(4f));
    }

    private IEnumerator ClearFeedbackAfterDelay(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        transactionFeedbackMessage = "";
        UpdateDynamicCalculations();
    }

    // =========================================================================
    // CLICKABLE CHECKBOX TEXT LINKS
    // =========================================================================

    private void SetupTMPLinkHandler()
    {
        if (dynamicCalculationText == null) return;

        dynamicCalculationText.raycastTarget = true;

        TMPLinkHandler handler = dynamicCalculationText.GetComponent<TMPLinkHandler>();
        if (handler == null)
        {
            handler = dynamicCalculationText.gameObject.AddComponent<TMPLinkHandler>();
        }
        handler.onOptionClicked = (index) =>
        {
            SelectDuration(index);
        };
    }

    // =========================================================================
    // AUTO-WIRING OF SCENE BUTTONS
    // =========================================================================

    [ContextMenu("Auto-Wire Scene Buttons")]
    public void AutoWireSceneButtons()
    {
        // 1. Bank Main Buttons
        if (bankMainPanel != null)
        {
            Button fdBtn = FindButtonByName(bankMainPanel, "FD");
            if (fdBtn != null && fdBtn.onClick.GetPersistentEventCount() == 0)
            {
                fdBtn.onClick.RemoveAllListeners();
                fdBtn.onClick.AddListener(() => OpenStatusTable(0));
            }

            mainLoanButton = FindButtonByName(bankMainPanel, "Loan");
            if (mainLoanButton != null && mainLoanButton.onClick.GetPersistentEventCount() == 0)
            {
                mainLoanButton.onClick.RemoveAllListeners();
                mainLoanButton.onClick.AddListener(() => OpenStatusTable(1));
            }

            Button emgBtn = FindButtonByName(bankMainPanel, "Emergency Funds", "Emergency");
            if (emgBtn != null && emgBtn.onClick.GetPersistentEventCount() == 0)
            {
                emgBtn.onClick.RemoveAllListeners();
                emgBtn.onClick.AddListener(() => OpenStatusTable(2));
            }
        }

        // 2. Status Table Buttons
        if (statusTablePanel != null)
        {
            Button backBtn = FindButtonByName(statusTablePanel, "Back");
            if (backBtn != null && backBtn.onClick.GetPersistentEventCount() == 0)
            {
                backBtn.onClick.RemoveAllListeners();
                backBtn.onClick.AddListener(ShowBankMain);
            }

            statusCreateNewButton = FindButtonByName(statusTablePanel, "Create New", "Apply");
            if (statusCreateNewButton != null && statusCreateNewButton.onClick.GetPersistentEventCount() == 0)
            {
                statusCreateNewButton.onClick.RemoveAllListeners();
                statusCreateNewButton.onClick.AddListener(OpenApplicationScreen);
            }
        }

        // 3. Application Buttons
        if (applicationPanel != null)
        {
            Button backBtn = FindButtonByName(applicationPanel, "Back");
            if (backBtn != null && backBtn.onClick.GetPersistentEventCount() == 0)
            {
                backBtn.onClick.RemoveAllListeners();
                backBtn.onClick.AddListener(BackFromApplication);
            }

            applicationConfirmButton = FindButtonByName(applicationPanel, "Create New", "Apply");
            if (applicationConfirmButton != null && applicationConfirmButton.onClick.GetPersistentEventCount() == 0)
            {
                applicationConfirmButton.onClick.RemoveAllListeners();
                applicationConfirmButton.onClick.AddListener(ConfirmApplication);
            }
        }
    }

    private Button FindButtonByName(GameObject parent, params string[] possibleNames)
    {
        Button[] allButtons = parent.GetComponentsInChildren<Button>(true);
        foreach (var btn in allButtons)
        {
            foreach (var name in possibleNames)
            {
                if (btn.gameObject.name.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                    btn.gameObject.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return btn;
                }
            }
        }
        return null;
    }

    // =========================================================================
    // MONEY FORMATTER (USES "AU")
    // =========================================================================

    public string FormatMoney(float amount)
    {
        try
        {
            return $"{currencySymbol} " + amount.ToString("N0", new CultureInfo("en-IN"));
        }
        catch
        {
            return $"{currencySymbol} " + amount.ToString("N0");
        }
    }
}

/// <summary>
/// Helper component that detects clicks on TextMeshPro link tags or lines (<link="id">text</link>).
/// </summary>
public class TMPLinkHandler : MonoBehaviour, IPointerClickHandler
{
    public Action<int> onOptionClicked;
    private TextMeshProUGUI textMesh;

    void Awake()
    {
        textMesh = GetComponent<TextMeshProUGUI>();
        if (textMesh != null)
        {
            textMesh.raycastTarget = true;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (textMesh == null) return;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(textMesh, eventData.position, null);
        if (linkIndex != -1)
        {
            TMP_LinkInfo linkInfo = textMesh.textInfo.linkInfo[linkIndex];
            if (int.TryParse(linkInfo.GetLinkID(), out int optIndex))
            {
                onOptionClicked?.Invoke(optIndex);
                return;
            }
        }

        int lineIndex = TMP_TextUtilities.FindIntersectingLine(textMesh, eventData.position, null);
        if (lineIndex != -1 && textMesh.textInfo != null && lineIndex < textMesh.textInfo.lineInfo.Length)
        {
            var lineInfo = textMesh.textInfo.lineInfo[lineIndex];
            int firstChar = lineInfo.firstCharacterIndex;
            int lastChar = lineInfo.lastCharacterIndex;

            for (int i = 0; i < textMesh.textInfo.linkCount; i++)
            {
                var link = textMesh.textInfo.linkInfo[i];
                if (link.linkTextfirstCharacterIndex >= firstChar && link.linkTextfirstCharacterIndex <= lastChar)
                {
                    if (int.TryParse(link.GetLinkID(), out int lineOpt))
                    {
                        onOptionClicked?.Invoke(lineOpt);
                        return;
                    }
                }
            }
        }
    }
}