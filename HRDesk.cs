using UnityEngine;
using DreamHotel.UnlockSystem;

[RequireComponent(typeof(BoxCollider))]
public class HRDesk : MonoBehaviour
{
    [Header("HR Settings")]
    public EmployeeManager employeeManager;
    public int hireCost = 75;
    public TextMesh hintText;

    private bool playerNearby;

    private void Awake()
    {
        if (employeeManager == null)
            employeeManager = FindFirstObjectByType<EmployeeManager>();

        if (employeeManager == null)
            Debug.LogWarning("[HRDesk] No EmployeeManager assigned or found in scene.", this);
    }

    private void Start()
    {
        RestoreHiredEmployees();
        UpdateHintText();
    }

    // Re-hires employees that were unlocked in a previous session, in order, so unlocks persist across reloads.
    private void RestoreHiredEmployees()
    {
        if (employeeManager == null) return;

        int previouslyUnlocked = 0;
        while (previouslyUnlocked < employeeManager.maxEmployees && SaveManager.IsEmployeeUnlocked(previouslyUnlocked))
            previouslyUnlocked++;

        for (int i = employeeManager.employees.Count; i < previouslyUnlocked; i++)
            employeeManager.HireEmployee();
    }

    private bool AllSlotsHired()
    {
        return employeeManager != null && employeeManager.employees.Count >= employeeManager.maxEmployees;
    }

    private void UpdateHintText()
    {
        if (hintText == null) return;

        hintText.text = AllSlotsHired()
            ? $"HR Desk\nUpgrade: ${employeeManager.upgradeCost}\nPress E"
            : $"HR Desk\nHire: ${hireCost}\nPress E";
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
        {
            if (AllSlotsHired())
                TryUpgradeEmployee();
            else
                TryHireEmployee();
        }
    }

    // Hires employees strictly in order: employee N can't be hired before employee N-1
    // because the next hire always fills employees.Count (0, 1, 2, ...).
    public bool TryHireEmployee()
    {
        if (employeeManager == null || AllSlotsHired())
            return false;

        if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendCash(hireCost))
            return false;

        int hiredIndex = employeeManager.employees.Count;
        if (employeeManager.HireEmployee() == null)
            return false;

        SaveManager.SaveEmployeeUnlocked(hiredIndex, true);
        UpdateHintText();

        if (DebugConfig.Enabled)
            Debug.Log($"[HRDesk] Employee Unlocked: index {hiredIndex}", this);

        return true;
    }

    public bool TryUpgradeEmployee()
    {
        if (employeeManager == null || employeeManager.employees.Count == 0)
            return false;

        bool upgraded = employeeManager.UpgradeEmployee(employeeManager.employees[0]);
        if (upgraded)
            UpdateHintText();
        return upgraded;
    }
}
