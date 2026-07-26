using UnityEngine;

public enum UpgradeType
{
    MoveSpeed,
    CarryCapacity,
    Profit,
    ServeSpeed,
    CleaningSpeed,
    MoneyMagnet
}

[RequireComponent(typeof(BoxCollider))]
public class UpgradeZone : MonoBehaviour
{
    [Header("Upgrade Settings")]
    public UpgradeType upgradeType;
    public int basePrice = 50;
    public int priceIncrease = 25;
    public int currentLevel = 1;
    public int currentPrice = 50;

    [Header("Debug UI")]
    public TextMesh priceText;
    public string actionHint = "Press E to upgrade";

    [Header("References")]
    public PlayerUpgradeStats playerStats;

    private void Awake()
    {
        if (currentPrice <= 0)
            currentPrice = basePrice;

        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerUpgradeStats>();
    }

    private void Start()
    {
        UpdatePriceText();
    }

    private void UpdatePriceText()
    {
        if (priceText != null)
        {
            priceText.text = $"{upgradeType}\n${currentPrice}\n{actionHint}";
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            TryPurchaseUpgrade();
        }
    }

    public bool TryPurchaseUpgrade()
    {
        if (EconomyManager.Instance == null || playerStats == null)
            return false;

        if (!EconomyManager.Instance.SpendCash(currentPrice))
            return false;

        currentLevel++;
        currentPrice += priceIncrease;
        ApplyUpgrade();
        UpdatePriceText();
        return true;
    }

    private void ApplyUpgrade()
    {
        switch (upgradeType)
        {
            case UpgradeType.MoveSpeed:
                playerStats.UpgradeMoveSpeed();
                break;
            case UpgradeType.CarryCapacity:
                playerStats.UpgradeCarryCapacity();
                break;
            case UpgradeType.Profit:
                playerStats.UpgradeProfit();
                break;
            case UpgradeType.ServeSpeed:
                playerStats.UpgradeServeSpeed();
                break;
            case UpgradeType.CleaningSpeed:
                playerStats.UpgradeCleaningSpeed();
                break;
            case UpgradeType.MoneyMagnet:
                playerStats.UpgradeMoneyMagnet();
                break;
        }
    }
}
