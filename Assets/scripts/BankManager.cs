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
/// 1. Replaced all emoji/box glyphs with clean text "AU" for currency (e.g. AU 50,000). No more broken boxes!
/// 2. Clean visual layout separation:
///    - Heading text (Title, subtitle, Deposit amount (AU), and Live Available Balance / Warning) sits ABOVE the input field.
///    - InputField sits in the middle.
///    - Calculation text (Duration checkboxes, principal, and return calculations) sits BELOW the input field with NO duplicate title.
/// 3. Handled across all 3 products: Fixed Deposit, Personal Loan, and Emergency Fund.
/// 4. Clickable checkboxes [X] directly inside the calculation text.
/// 5. Automatically cleans up any old duration buttons.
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

    [Header("Dashboard UI (Text Mesh Pro)")]
    public TextMeshProUGUI creditScoreText;
    public TextMeshProUGUI ageText;
    public TextMeshProUGUI netWorthText;
    public TextMeshProUGUI bankBalanceText;

    [Header("Status Table UI")]
    public TextMeshProUGUI definitionText;
    public TextMeshProUGUI recentsAndStatusText; // Formatted ledger / table

    [Header("Application UI & Inputs")]
    public TextMeshProUGUI applicationHeaderLabel; // Sits ABOVE input field (Title, Subtitle, Deposit amount, Live balance)
    public TMP_InputField amountInputField;       // Sits in the MIDDLE (user types custom amount here)
    public TextMeshProUGUI dynamicCalculationText; // Sits BELOW input field (Duration checkboxes & calculations ONLY)

    [Header("Player Financial Stats")]
    public int creditScore = 780;
    public int age = 25;
    public float netWorth = 50f;
    public float bankBalance = 50f;

    [Header("Duration Selection (0 = 10 yrs, 1 = 20 yrs, 2 = 30 yrs)")]
    public int selectedDurationIndex = 0; // Default to 10 yrs

    [Header("Currency Symbol")]
    public string currencySymbol = "AU"; // Uses AU as requested (no emoji, no boxes)

    // Transaction Record
    [System.Serializable]
    public class BankTransaction
    {
        public ProductType product;
        public float amount;
        public int durationYears;
        public float interestRate;
        public float calculatedValue; // Maturity or EMI
        public string status;
        public string timestamp;

        public BankTransaction(ProductType prod, float amt, int tenure, float rate, float calcVal, string stat)
        {
            product = prod;
            amount = amt;
            durationYears = tenure;
            interestRate = rate;
            calculatedValue = calcVal;
            status = stat;
            timestamp = "Just Now";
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
    }

    private void OnDisable()
    {
        MoneyManager.OnMoneyChanged -= HandleCentralMoneyChanged;
    }

    private void HandleCentralMoneyChanged(float newMoney)
    {
        bankBalance = newMoney;
        UpdateDashboardUI();
    }

    void Start()
    {
        if (MoneyManager.Instance != null)
        {
            bankBalance = MoneyManager.Instance.CurrentMoney;
        }
        RemoveDurationButtons();
        AutoWireSceneButtons();
        SetupTMPLinkHandler();
        ConfigureHeaderLayout();

        ShowBankMain();
        UpdateDashboardUI();

        if (amountInputField != null)
        {
            amountInputField.onValueChanged.AddListener(OnInputAmountChanged);
        }
    }

    void Update()
    {
        // Keep dashboard texts up to date
        UpdateDashboardUI();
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

    /// <summary>
    /// Removes any previous floating duration selector button container so only the checkboxes remain.
    /// </summary>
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
    // NAVIGATION METHODS
    // =========================================================================

    public void ShowBankMain()
    {
        if (bankMainPanel != null) bankMainPanel.SetActive(true);
        if (statusTablePanel != null) statusTablePanel.SetActive(false);
        if (applicationPanel != null) applicationPanel.SetActive(false);

        transactionFeedbackMessage = "";
        UpdateDashboardUI();
    }

    public void OpenStatusTable(int productIndex)
    {
        currentProduct = (ProductType)productIndex;

        // Default duration index per product
        if (currentProduct == ProductType.FD) selectedDurationIndex = 2; // 5 years
        else if (currentProduct == ProductType.Loan) selectedDurationIndex = 1; // 3 years
        else selectedDurationIndex = 1; // 3 months

        if (bankMainPanel != null) bankMainPanel.SetActive(false);
        if (statusTablePanel != null) statusTablePanel.SetActive(true);
        if (applicationPanel != null) applicationPanel.SetActive(false);

        transactionFeedbackMessage = "";
        UpdateStatusTableContent();
    }

    public void OpenApplicationScreen()
    {
        if (statusTablePanel != null) statusTablePanel.SetActive(false);
        if (applicationPanel != null) applicationPanel.SetActive(true);

        RemoveDurationButtons();
        ConfigureHeaderLayout();
        transactionFeedbackMessage = "";

        // Pre-fill input field with default requested amounts
        if (amountInputField != null)
        {
            switch (currentProduct)
            {
                case ProductType.FD:
                    amountInputField.text = activeFdAmount > 0 ? activeFdAmount.ToString("F0") : "100";
                    break;
                case ProductType.Loan:
                    amountInputField.text = activeLoanAmount > 0 ? activeLoanAmount.ToString("F0") : "500";
                    break;
                case ProductType.EmergencyFund:
                    amountInputField.text = activeEmergencyAmount > 0 ? activeEmergencyAmount.ToString("F0") : "50";
                    break;
            }
        }

        UpdateDynamicCalculations();
    }

    public void BackFromApplication()
    {
        if (applicationPanel != null) applicationPanel.SetActive(false);
        if (statusTablePanel != null) statusTablePanel.SetActive(true);

        transactionFeedbackMessage = "";
        UpdateStatusTableContent();
    }

    // =========================================================================
    // DURATION / CHECKBOX SELECTION
    // =========================================================================

    public void SelectDuration(int index)
    {
        selectedDurationIndex = Mathf.Clamp(index, 0, 2);

        // If Emergency Fund, selecting tier updates default amount to 1 mo, 2 mo, or 3 mo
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
        }

        // Net worth accounts for liquid cash, active deposits, and outstanding debts
        netWorth = bankBalance + activeFdAmount + activeEmergencyAmount - activeLoanAmount;

        if (creditScoreText != null) creditScoreText.text = creditScore.ToString();
        if (ageText != null) ageText.text = age.ToString();
        if (netWorthText != null) netWorthText.text = FormatMoney(netWorth);
        if (bankBalanceText != null) bankBalanceText.text = FormatMoney(bankBalance);
    }

    public void UpdateStatusTableContent()
    {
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
                        "<color=#E0F2F1>A Personal Loan provides immediate liquid capital based on your credit score, repayable over structured monthly EMIs with a fixed interest rate.</color>";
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
                        fdTable += "<i><color=#90A4AE>No deposits recorded yet. Apply below to start earning guaranteed interest!</color></i>\n";
                    }
                    else
                    {
                        foreach (var tx in fdHistory)
                        {
                            string statusColor = tx.status == "ACTIVE" ? "#00E676" : "#4FC3F7";
                            fdTable += $"Fixed Deposit      │ {FormatMoney(tx.amount),-10} │ {tx.durationYears} Years   │ {FormatMoney(tx.calculatedValue),-14} │ <color={statusColor}><b>{tx.status}</b></color>\n";
                        }
                    }

                    fdTable +=
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n" +
                        $"<color=#B2DFDB><i>Total Active Deposits: {FormatMoney(activeFdAmount)}  |  Guaranteed Simple Interest</i></color>";
                    recentsAndStatusText.text = fdTable;
                    break;

                case ProductType.Loan:
                    string loanTable =
                        "<b><size=115%><color=#FFF9C4>RECENT LOAN TRANSACTIONS & STATUS TABLE</color></size></b>\n" +
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n" +
                        "<b><color=#E0F2F1>Product Type</color></b>       │ <b><color=#E0F2F1>Loan Amount</color></b>   │ <b><color=#E0F2F1>Tenure</color></b>    │ <b><color=#E0F2F1>Monthly EMI</color></b>    │ <b><color=#E0F2F1>Status</color></b>\n" +
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n";

                    if (loanHistory.Count == 0)
                    {
                        loanTable += "<i><color=#90A4AE>No loan records found. Apply below to request funding based on credit score.</color></i>\n";
                    }
                    else
                    {
                        foreach (var tx in loanHistory)
                        {
                            string statusColor = tx.status == "DISBURSED" ? "#FFB74D" : "#00E676";
                            loanTable += $"Personal Loan      │ {FormatMoney(tx.amount),-10} │ {tx.durationYears} Years   │ {FormatMoney(tx.calculatedValue),-14} │ <color={statusColor}><b>{tx.status}</b></color>\n";
                        }
                    }

                    loanTable +=
                        "<color=#80CBC4>─────────────────────────────────────────────────────────────</color>\n" +
                        $"<color=#B2DFDB><i>Active Borrowing: {FormatMoney(activeLoanAmount)}  |  Interest: 10% p.a.</i></color>";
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
                        emgTable += "<i><color=#90A4AE>No emergency reserves deposited yet. Save cash to protect against burnout & crises.</color></i>\n";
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
        }

        float inputVal = 0f;
        if (amountInputField != null)
        {
            string clean = amountInputField.text.Replace("AU", "").Replace("₹", "").Replace("🪙", "").Replace(",", "").Trim();
            float.TryParse(clean, out inputVal);
        }

        // Live Balance Check
        bool isInsufficient = false;
        string balanceStatusLine = "";

        if (currentProduct == ProductType.FD || currentProduct == ProductType.EmergencyFund)
        {
            float targetAmount = inputVal;
            if (targetAmount > bankBalance)
            {
                isInsufficient = true;
                balanceStatusLine = $"<color=#FF5252><b>⚠️ Insufficient Balance! (Available: {FormatMoney(bankBalance)})</b></color>";
            }
            else
            {
                balanceStatusLine = $"<color=#A7FFEB>Available Bank Balance: {FormatMoney(bankBalance)}</color>";
            }
        }
        else
        {
            balanceStatusLine = $"<color=#A7FFEB>Current Bank Balance: {FormatMoney(bankBalance)}</color>";
        }

        if (!string.IsNullOrEmpty(transactionFeedbackMessage))
        {
            balanceStatusLine = transactionFeedbackMessage;
        }

        // Checkbox styling (Pure ASCII: [X] and [  ])
        string checkedBox = "<color=#00E676><b>[X]</b></color>"; // Green check
        string uncheck = "<color=#B0BEC5><b>[  ]</b></color>";    // Silver box

        switch (currentProduct)
        {
            case ProductType.FD:
                if (inputVal <= 0) inputVal = activeFdAmount > 0 ? activeFdAmount : 100f;

                // 1. HEADING (Above Input Field in applicationHeaderLabel)
                if (applicationHeaderLabel != null)
                {
                    applicationHeaderLabel.text =
                        $"<size=125%><b><color=#FFFFFF>Open a Fixed Deposit</color></b></size>\n" +
                        $"<color=#E0F2F1>Choose how much money you want to lock away.</color>\n" +
                        $"<color=#FFE082><b>Deposit amount ({currencySymbol})</b></color>\n" +
                        $"{balanceStatusLine}";
                }

                // 2. CALCULATION ONLY (Below Input Field in dynamicCalculationText)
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
                if (inputVal <= 0) inputVal = activeLoanAmount > 0 ? activeLoanAmount : 500f;

                // 1. HEADING (Above Input Field in applicationHeaderLabel)
                if (applicationHeaderLabel != null)
                {
                    applicationHeaderLabel.text =
                        $"<size=125%><b><color=#FFFFFF>PERSONAL LOAN APPLICATION</color></b></size>\n" +
                        $"<color=#E0F2F1>Apply for an instant personal loan based on your credit score.</color>\n" +
                        $"<color=#FFE082><b>Loan amount ({currencySymbol})</b></color>\n" +
                        $"{balanceStatusLine}";
                }

                // 2. CALCULATION ONLY (Below Input Field in dynamicCalculationText)
                int loanYears = selectedDurationIndex == 0 ? 10 : (selectedDurationIndex == 1 ? 20 : 30);
                int loanMonths = loanYears * 12;
                float annualRate = 0.10f;
                float monthlyRate = annualRate / 12f;

                float emiFactor = Mathf.Pow(1f + monthlyRate, loanMonths);
                float monthlyEMI = inputVal * monthlyRate * emiFactor / (emiFactor - 1f);
                float totalRepayment = monthlyEMI * loanMonths;

                string lCheck1 = selectedDurationIndex == 0 ? $"{checkedBox} <color=#FFFFFF><b>10 Years (120 months)</b></color>" : $"{uncheck} <color=#E0E0E0>10 Years (120 months)</color>";
                string lCheck2 = selectedDurationIndex == 1 ? $"{checkedBox} <color=#FFFFFF><b>20 Years (240 months)</b></color>" : $"{uncheck} <color=#E0E0E0>20 Years (240 months)</color>";
                string lCheck3 = selectedDurationIndex == 2 ? $"{checkedBox} <color=#FFFFFF><b>30 Years (360 months)</b></color>" : $"{uncheck} <color=#E0E0E0>30 Years (360 months)</color>";

                if (dynamicCalculationText != null)
                {
                    dynamicCalculationText.text =
                        $"<b><color=#FFF9C4>Repayment duration (Click to Select)</color></b>\n" +
                        $"<link=\"0\">{lCheck1}</link>\n" +
                        $"<link=\"1\">{lCheck2}</link>\n" +
                        $"<link=\"2\">{lCheck3}</link>\n\n" +
                        $"<b><color=#CFD8DC>Interest rate</color></b>\n" +
                        $"<color=#FFFFFF><b>10% p.a.</b></color>\n\n" +
                        $"<b><color=#80D8FF>Monthly EMI</color></b>\n" +
                        $"<size=125%><color=#FFD54F><b>{FormatMoney(monthlyEMI)}</b></color></size>\n\n" +
                        $"<b><color=#CFD8DC>Total repayment</color></b>\n" +
                        $"<size=120%><color=#FF8A80><b>{FormatMoney(totalRepayment)}</b></color></size>";
                }
                break;

            case ProductType.EmergencyFund:
                if (inputVal <= 0) inputVal = activeEmergencyAmount > 0 ? activeEmergencyAmount : 50f;

                // 1. HEADING (Above Input Field in applicationHeaderLabel)
                if (applicationHeaderLabel != null)
                {
                    applicationHeaderLabel.text =
                        $"<size=125%><b><color=#FFFFFF>EMERGENCY FUND</color></b></size>\n" +
                        $"<color=#E0F2F1>Lock savings to secure your living expenses against unexpected events.</color>\n" +
                        $"<color=#FFE082><b>Deposit amount ({currencySymbol})</b></color>\n" +
                        $"{balanceStatusLine}";
                }

                // 2. CALCULATION ONLY (Below Input Field in dynamicCalculationText)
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
    // CONFIRM TRANSACTION & WITHDRAWAL
    // =========================================================================

    public void ConfirmApplication()
    {
        float inputVal = 0f;
        if (amountInputField != null)
        {
            string clean = amountInputField.text.Replace("AU", "").Replace("₹", "").Replace("🪙", "").Replace(",", "").Trim();
            float.TryParse(clean, out inputVal);
        }

        if (inputVal <= 0)
        {
            ShowFeedback("<color=#FF5252><b>❌ Please enter a valid amount greater than 0!</b></color>");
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
                    }

                    netWorth += (maturity - inputVal);
                    creditScore += 15;

                    fdHistory.Insert(0, new BankTransaction(ProductType.FD, inputVal, tenure, rate * 100f, maturity, "ACTIVE"));
                    Debug.Log($"[Bank] FD of {FormatMoney(inputVal)} opened for {tenure} years. Will mature with interest when decades pass!");
                }
                else
                {
                    ShowFeedback($"<color=#FF1744><b>❌ Insufficient Balance! You have {FormatMoney(bankBalance)} available.</b></color>");
                    return;
                }
                break;

            case ProductType.Loan:
                bankBalance += inputVal;
                activeLoanAmount += inputVal;
                if (MoneyManager.Instance != null)
                {
                    MoneyManager.Instance.AddMoney(inputVal);
                }

                int loanTenure = selectedDurationIndex == 0 ? 10 : (selectedDurationIndex == 1 ? 20 : 30);
                int months = loanTenure * 12;
                float mRate = 0.10f / 12f;
                float factor = Mathf.Pow(1f + mRate, months);
                float emi = inputVal * mRate * factor / (factor - 1f);
                float totalRepay = emi * months;

                netWorth -= (totalRepay - inputVal);
                creditScore += 5;

                loanHistory.Insert(0, new BankTransaction(ProductType.Loan, inputVal, loanTenure, 10f, emi, "DISBURSED"));
                Debug.Log($"[Bank] Loan of {FormatMoney(inputVal)} disbursed for {loanTenure} years.");
                break;

            case ProductType.EmergencyFund:
                if (bankBalance >= inputVal)
                {
                    bankBalance -= inputVal;
                    activeEmergencyAmount += inputVal;
                    if (MoneyManager.Instance != null)
                    {
                        MoneyManager.Instance.SpendMoney(inputVal);
                    }
                    float coverage = MonthlyEssentialExpenses > 0 ? (activeEmergencyAmount / MonthlyEssentialExpenses) : 1f;

                    netWorth += inputVal * 0.05f;
                    creditScore += 15;

                    emergencyHistory.Insert(0, new BankTransaction(ProductType.EmergencyFund, inputVal, (int)coverage, 0f, coverage, "ON TRACK"));
                    Debug.Log($"[Bank] Emergency fund allocated {FormatMoney(inputVal)} ({coverage:F1} months).");
                }
                else
                {
                    ShowFeedback($"<color=#FF1744><b>❌ Insufficient Balance! You have {FormatMoney(bankBalance)} available.</b></color>");
                    return;
                }
                break;
        }

        // All 3 dashboard values updated!
        UpdateDashboardUI();

        // Return to Status Table where updated ledger shows immediately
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

            Button loanBtn = FindButtonByName(bankMainPanel, "Loan");
            if (loanBtn != null && loanBtn.onClick.GetPersistentEventCount() == 0)
            {
                loanBtn.onClick.RemoveAllListeners();
                loanBtn.onClick.AddListener(() => OpenStatusTable(1));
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

            Button createBtn = FindButtonByName(statusTablePanel, "Create New", "Apply");
            if (createBtn != null && createBtn.onClick.GetPersistentEventCount() == 0)
            {
                createBtn.onClick.RemoveAllListeners();
                createBtn.onClick.AddListener(OpenApplicationScreen);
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

            Button applyBtn = FindButtonByName(applicationPanel, "Create New", "Apply");
            if (applyBtn != null && applyBtn.onClick.GetPersistentEventCount() == 0)
            {
                applyBtn.onClick.RemoveAllListeners();
                applyBtn.onClick.AddListener(ConfirmApplication);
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
/// Enables clicking checkboxes directly in the text!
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

        // 1. Direct link intersection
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

        // 2. Line intersection fallback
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
