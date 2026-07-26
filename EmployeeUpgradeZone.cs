using UnityEngine;

public enum EmployeeUpgradeType
{
    MoveSpeed,
    CarryCapacity,
    WorkSpeed
}

[RequireComponent(typeof(BoxCollider))]
public class EmployeeUpgradeZone : MonoBehaviour
{
    [Header("Upgrade Settings")]
    public EmployeeUpgradeType upgradeType;
    public int basePrice = 80;
    public int priceIncrease = 40;
    public int currentLevel = 1;
    public int currentPrice = 80;

    [Header("References")]
    public EmployeeManager employeeManager;
    public TextMesh priceText;

    private bool playerNearby;

    private void Awake()
    {
        if (employeeManager == null)
            employeeManager = FindFirstObjectByType<EmployeeManager>();

        if (currentPrice <= 0)
            currentPrice = basePrice;
    }

    private void Start()
    {
        UpdatePriceText();
    }

    private void UpdatePriceText()
    {
        if (priceText != null)
        {
            priceText.text = $"{upgradeType}\n${currentPrice}\nPress E";
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            playerNearby = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerNearby = false;
    }

    private void Update()
    {
        if (!playerNearby)
            return;

        if (Input.GetKeyDown(KeyCode.E))
            TryUpgradeEmployee();
    }

    public bool TryUpgradeEmployee()
    {
        if (employeeManager == null || employeeManager.employees.Count == 0)
            return false;

        if (EconomyManager.Instance == null)
            return false;

        if (!EconomyManager.Instance.SpendCash(currentPrice))
            return false;

        EmployeeWorker worker = employeeManager.employees[0];
        ApplyUpgrade(worker);
        currentLevel++;
        currentPrice += priceIncrease;
        UpdatePriceText();
        return true;
    }

    private void ApplyUpgrade(EmployeeWorker worker)
    {
        if (worker == null)
            return;

        switch (upgradeType)
        {
            case EmployeeUpgradeType.MoveSpeed:
                worker.moveSpeed += 0.5f;
                break;
            case EmployeeUpgradeType.CarryCapacity:
                worker.carryCapacity += 1;
                break;
            case EmployeeUpgradeType.WorkSpeed:
                worker.workSpeed += 0.25f;
                break;
        }
    }
}
