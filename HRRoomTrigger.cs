using UnityEngine;

[RequireComponent(typeof(Collider))]
public class HRRoomTrigger : MonoBehaviour
{
    [Header("HR Room")]
    [SerializeField] private PlayerUpgradeUI upgradePanel;
    [Header("Optional: Employee Upgrade Panel")]
    [SerializeField] private EmployeeUpgradeUI employeeUpgradePanel;
    [SerializeField] private bool openOnEnter = true;

    private bool _hasOpened;

    private void Reset()
    {
        Collider c = GetComponent<Collider>();
        if (c != null)
            c.isTrigger = true;
    }

    private void Awake()
    {
        if (upgradePanel == null)
            upgradePanel = FindFirstObjectByType<PlayerUpgradeUI>();

        if (employeeUpgradePanel == null)
            employeeUpgradePanel = FindFirstObjectByType<EmployeeUpgradeUI>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!openOnEnter || _hasOpened)
            return;

        if (!other.CompareTag("Player"))
            return;

        _hasOpened = true;

        // If an EmployeeUpgradeUI is assigned/openable, prefer it so players can
        // purchase and upgrade employees specifically. Otherwise fall back to
        // the generic player upgrade panel.
        if (employeeUpgradePanel != null)
        {
            employeeUpgradePanel.OpenPanel();
            return;
        }

        if (upgradePanel != null)
            upgradePanel.OpenPanel();
    }

    public void ResetTrigger()
    {
        _hasOpened = false;
    }
}
