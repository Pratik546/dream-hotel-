using UnityEngine;

/// <summary>
/// Trigger for HR room
/// Opens upgrade panel when player enters
/// Can show employee unlocks and upgrades
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class HRRoomUpgradeTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private UpgradePanel upgradePanel;
    [SerializeField] private PlayerUpgradeUI playerUpgradePanel;
    [SerializeField] private EmployeeUpgradeUI employeeUpgradePanel;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private BoxCollider _triggerCollider;

    private void Awake()
    {
        // Ensure the trigger collider exists and is configured correctly.
        _triggerCollider = GetComponent<BoxCollider>();
        if (_triggerCollider == null)
            _triggerCollider = gameObject.AddComponent<BoxCollider>();

        _triggerCollider.isTrigger = true;

        // Find UI panels automatically when not assigned.
        if (upgradePanel == null)
            upgradePanel = FindFirstObjectByType<UpgradePanel>();

        if (playerUpgradePanel == null)
            playerUpgradePanel = FindFirstObjectByType<PlayerUpgradeUI>();

        if (employeeUpgradePanel == null)
            employeeUpgradePanel = FindFirstObjectByType<EmployeeUpgradeUI>();

        if (upgradePanel == null && playerUpgradePanel == null && employeeUpgradePanel == null && debugLogs)
            Debug.LogWarning("[HRRoomUpgradeTrigger] No upgrade UI panel found in scene!");
    }

    private void OnValidate()
    {
        BoxCollider collider = GetComponent<BoxCollider>();
        if (collider != null)
            collider.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (employeeUpgradePanel != null)
        {
            employeeUpgradePanel.OpenPanel();
            if (debugLogs)
                Debug.Log("[HRRoomUpgradeTrigger] Player entered HR room, employee upgrade panel opened");
            return;
        }

        if (playerUpgradePanel != null)
        {
            playerUpgradePanel.OpenPanel();
            if (debugLogs)
                Debug.Log("[HRRoomUpgradeTrigger] Player entered HR room, player upgrade panel opened");
            return;
        }

        if (upgradePanel != null)
        {
            upgradePanel.OpenPanel();
            if (debugLogs)
                Debug.Log("[HRRoomUpgradeTrigger] Player entered HR room, upgrade panel opened");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (employeeUpgradePanel != null)
        {
            employeeUpgradePanel.ClosePanel();
            if (debugLogs)
                Debug.Log("[HRRoomUpgradeTrigger] Player left HR room, employee upgrade panel closed");
            return;
        }

        if (playerUpgradePanel != null)
        {
            playerUpgradePanel.ClosePanel();
            if (debugLogs)
                Debug.Log("[HRRoomUpgradeTrigger] Player left HR room, player upgrade panel closed");
            return;
        }

        if (upgradePanel != null)
        {
            upgradePanel.ClosePanel();
            if (debugLogs)
                Debug.Log("[HRRoomUpgradeTrigger] Player left HR room, upgrade panel closed");
        }
    }
}
