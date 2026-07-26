using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// UI Panel for player upgrades in HR room
/// Shows current stats and upgrade buttons
/// </summary>
public class UpgradePanel : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Button capacityButton;
    [SerializeField] private Button speedButton;
    [SerializeField] private Button profitButton;
    [SerializeField] private Button closeButton;

    [Header("Display Texts")]
    [SerializeField] private TextMeshProUGUI capacityText;
    [SerializeField] private TextMeshProUGUI capacityCostText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI speedCostText;
    [SerializeField] private TextMeshProUGUI profitText;
    [SerializeField] private TextMeshProUGUI profitCostText;
    [SerializeField] private TextMeshProUGUI playerCashText;

    [Header("Feedback")]
    [SerializeField] private float upgradeAnimationDuration = 0.5f;
    [SerializeField] private Color upgradeHighlightColor = Color.yellow;
    [SerializeField] private AudioClip upgradeSound;
    private AudioSource audioSource;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private PlayerUpgradeManager _upgradeManager;
    private CanvasGroup _canvasGroupCached;
    private bool _isOpen = false;

    private void Awake()
    {
        _canvasGroupCached = canvasGroup;
        if (_canvasGroupCached == null)
            _canvasGroupCached = GetComponent<CanvasGroup>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        SetPanelActive(false);
    }

    private void Start()
    {
        _upgradeManager = PlayerUpgradeManager.Instance;

        if (_upgradeManager == null)
        {
            if (debugLogs)
                Debug.LogError("[UpgradePanel] PlayerUpgradeManager not found!");
            return;
        }

        // Subscribe to events
        _upgradeManager.OnCapacityUpgraded += UpdateCapacityDisplay;
        _upgradeManager.OnSpeedUpgraded += UpdateSpeedDisplay;
        _upgradeManager.OnProfitUpgraded += UpdateProfitDisplay;

        // Button listeners
        capacityButton.onClick.AddListener(OnCapacityButtonClicked);
        speedButton.onClick.AddListener(OnSpeedButtonClicked);
        profitButton.onClick.AddListener(OnProfitButtonClicked);
        closeButton.onClick.AddListener(ClosePanel);

        // Subscribe to economy updates
        if (EconomyManager.Instance)
            EconomyManager.Instance.OnCashChanged += UpdateCashDisplay;

        RefreshAllDisplays();
    }

    private void OnDestroy()
    {
        if (_upgradeManager != null)
        {
            _upgradeManager.OnCapacityUpgraded -= UpdateCapacityDisplay;
            _upgradeManager.OnSpeedUpgraded -= UpdateSpeedDisplay;
            _upgradeManager.OnProfitUpgraded -= UpdateProfitDisplay;
        }

        if (EconomyManager.Instance)
            EconomyManager.Instance.OnCashChanged -= UpdateCashDisplay;
    }

    /// <summary>
    /// Open the upgrade panel (called when player enters HR room)
    /// </summary>
    public void OpenPanel()
    {
        if (_isOpen)
            return;

        _isOpen = true;
        SetPanelActive(true);
        RefreshAllDisplays();

        if (debugLogs)
            Debug.Log("[UpgradePanel] Opened");
    }

    /// <summary>
    /// Close the upgrade panel
    /// </summary>
    public void ClosePanel()
    {
        if (!_isOpen)
            return;

        _isOpen = false;
        SetPanelActive(false);

        if (debugLogs)
            Debug.Log("[UpgradePanel] Closed");
    }

    private void SetPanelActive(bool active)
    {
        if (_canvasGroupCached != null)
        {
            _canvasGroupCached.alpha = active ? 1f : 0f;
            _canvasGroupCached.interactable = active;
            _canvasGroupCached.blocksRaycasts = active;
        }
    }

    private void OnCapacityButtonClicked()
    {
        if (debugLogs)
            Debug.Log("[UpgradePanel] Capacity upgrade clicked");

        if (_upgradeManager.TryUpgradeCapacity())
        {
            PlayUpgradeSound();
        }
        else
        {
            if (debugLogs)
                Debug.Log("[UpgradePanel] Capacity upgrade failed (max or insufficient funds)");
        }
    }

    private void OnSpeedButtonClicked()
    {
        if (debugLogs)
            Debug.Log("[UpgradePanel] Speed upgrade clicked");

        if (_upgradeManager.TryUpgradeSpeed())
        {
            PlayUpgradeSound();
        }
        else
        {
            if (debugLogs)
                Debug.Log("[UpgradePanel] Speed upgrade failed (max or insufficient funds)");
        }
    }

    private void OnProfitButtonClicked()
    {
        if (debugLogs)
            Debug.Log("[UpgradePanel] Profit upgrade clicked");

        if (_upgradeManager.TryUpgradeProfit())
        {
            PlayUpgradeSound();
        }
        else
        {
            if (debugLogs)
                Debug.Log("[UpgradePanel] Profit upgrade failed (max or insufficient funds)");
        }
    }

    private void UpdateCapacityDisplay(int newCapacity, int cost)
    {
        if (capacityText)
            capacityText.text = $"Capacity: {newCapacity} / {_upgradeManager.GetCurrentCapacity() + (8 - _upgradeManager.GetCurrentCapacity())}";

        UpdateCapacityCostDisplay();
    }

    private void UpdateSpeedDisplay(float newSpeed, int cost)
    {
        if (speedText)
            speedText.text = $"Speed: {newSpeed:F1}";

        UpdateSpeedCostDisplay();
    }

    private void UpdateProfitDisplay(float newMultiplier, int cost)
    {
        if (profitText)
            profitText.text = $"Profit: {newMultiplier:F2}x";

        UpdateProfitCostDisplay();
    }

    private void UpdateCashDisplay(int newCash)
    {
        if (playerCashText)
            playerCashText.text = $"Your Cash: ${newCash}";
    }

    private void RefreshAllDisplays()
    {
        if (_upgradeManager == null)
            return;

        // Capacity
        int capacity = _upgradeManager.GetCurrentCapacity();
        if (capacityText)
            capacityText.text = $"Capacity: {capacity} / 8";
        UpdateCapacityCostDisplay();

        // Speed
        float speed = _upgradeManager.GetCurrentSpeed();
        if (speedText)
            speedText.text = $"Speed: {speed:F1}";
        UpdateSpeedCostDisplay();

        // Profit
        float profit = _upgradeManager.GetCurrentProfitMultiplier();
        if (profitText)
            profitText.text = $"Profit: {profit:F2}x";
        UpdateProfitCostDisplay();

        // Cash
        if (EconomyManager.Instance)
            UpdateCashDisplay(EconomyManager.Instance.GetCash());
    }

    private void UpdateCapacityCostDisplay()
    {
        int cost = _upgradeManager.GetNextCapacityCost();
        if (capacityCostText)
            capacityCostText.text = cost > 0 ? $"${cost}" : "MAX";

        capacityButton.interactable = cost > 0;
    }

    private void UpdateSpeedCostDisplay()
    {
        int cost = _upgradeManager.GetNextSpeedCost();
        if (speedCostText)
            speedCostText.text = cost > 0 ? $"${cost}" : "MAX";

        speedButton.interactable = cost > 0;
    }

    private void UpdateProfitCostDisplay()
    {
        int cost = _upgradeManager.GetNextProfitCost();
        if (profitCostText)
            profitCostText.text = cost > 0 ? $"${cost}" : "MAX";

        profitButton.interactable = cost > 0;
    }

    private void PlayUpgradeSound()
    {
        if (upgradeSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(upgradeSound);
        }
    }
}
