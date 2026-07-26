using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Simple UI for hiring/upgrading employees from the HR room.
/// Hook buttons in the Inspector or use a prefab row that calls `OnHireButton(int)`.
/// This script is intentionally lightweight so you can wire your own UI elements.
/// </summary>
public class EmployeeUpgradeUI : MonoBehaviour
{
    [Header("UI")]
    public CanvasGroup canvasGroup;
    public Button closeButton;
    public Transform listRoot; // parent for dynamic rows
    public GameObject rowPrefab; // optional prefab with Text + Button

    [Header("References")]
    public EmployeeManager employeeManager;
    public PlayerUpgradeManager playerUpgradeManager;

    [Header("Config")]
    public int hireCost = 75;

    private bool _isOpen = false;

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (employeeManager == null)
            employeeManager = FindFirstObjectByType<EmployeeManager>();

        if (playerUpgradeManager == null)
            playerUpgradeManager = FindFirstObjectByType<PlayerUpgradeManager>();

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        SetPanelActive(false);
    }

    private void SetPanelActive(bool active)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = active ? 1f : 0f;
            canvasGroup.interactable = active;
            canvasGroup.blocksRaycasts = active;
        }
    }

    public void OpenPanel()
    {
        if (_isOpen) return;
        _isOpen = true;
        SetPanelActive(true);
        RefreshList();
    }

    public void ClosePanel()
    {
        if (!_isOpen) return;
        _isOpen = false;
        SetPanelActive(false);
    }

    public void RefreshList()
    {
        if (listRoot == null) return;

        // Clear children
        for (int i = listRoot.childCount - 1; i >= 0; i--)
            Destroy(listRoot.GetChild(i).gameObject);

        if (employeeManager == null)
            return;

        int unlocked = employeeManager.employees.Count;
        int slots = employeeManager.maxEmployees;

        for (int i = 0; i < slots; i++)
        {
            bool isUnlocked = i < unlocked;
            CreateRow(i, isUnlocked);
        }
    }

    private void CreateRow(int index, bool isUnlocked)
    {
        if (rowPrefab != null)
        {
            GameObject go = Instantiate(rowPrefab, listRoot);
            var texts = go.GetComponentsInChildren<TextMeshProUGUI>(true);
            TextMeshProUGUI title = texts != null && texts.Length > 0 ? texts[0] : null;
            TextMeshProUGUI subtitle = texts != null && texts.Length > 1 ? texts[1] : null;
            Button btn = go.GetComponentInChildren<Button>(true);

            if (title != null)
                title.text = isUnlocked ? $"Employee {index+1} - Hired" : $"Employee Slot {index+1}";
            if (subtitle != null)
                subtitle.text = isUnlocked ? "" : $"Hire: ${hireCost}";

            if (btn != null)
            {
                btn.interactable = !isUnlocked;
                int idx = index;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnHireButton(idx));
            }

            return;
        }

        // Fallback: create simple text+button row
        GameObject row = new GameObject($"EmployeeRow_{index}");
        row.transform.SetParent(listRoot, false);
        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.childControlHeight = true;
        h.childForceExpandHeight = false;

        GameObject labelObj = new GameObject("Label");
        labelObj.transform.SetParent(row.transform, false);
        TextMeshProUGUI lbl = labelObj.AddComponent<TextMeshProUGUI>();
        lbl.text = isUnlocked ? $"Employee {index+1} - Hired" : $"Employee Slot {index+1} - Hire: ${hireCost}";

        GameObject btnObj = new GameObject("Btn");
        btnObj.transform.SetParent(row.transform, false);
        Button b = btnObj.AddComponent<Button>();
        TextMeshProUGUI btLabel = btnObj.AddComponent<TextMeshProUGUI>();
        btLabel.text = isUnlocked ? "" : "Hire";
        b.interactable = !isUnlocked;
        int idx2 = index;
        b.onClick.AddListener(() => OnHireButton(idx2));
    }

    public void OnHireButton(int index)
    {
        if (playerUpgradeManager == null)
            playerUpgradeManager = FindFirstObjectByType<PlayerUpgradeManager>();

        if (playerUpgradeManager == null)
        {
            Debug.LogWarning("[EmployeeUpgradeUI] No PlayerUpgradeManager found to perform hire transaction.");
            return;
        }

        bool purchased = playerUpgradeManager.TryUnlockEmployee(index, hireCost);
        if (purchased)
        {
            // Refresh the list to reflect the unlocked employee
            RefreshList();
        }
        else
        {
            Debug.Log("[EmployeeUpgradeUI] Could not purchase employee. Insufficient funds or invalid index.");
        }
    }
}
