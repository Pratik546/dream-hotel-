using System.Collections.Generic;
using UnityEngine;

public class EmployeeManager : MonoBehaviour
{
    [Header("Employee Setup")]
    public GameObject employeePrefab;
    public Transform employeeSpawnPoint;
    public int maxEmployees = 3;
    public float spawnSpacing = 2f;

    [Header("Employee Upgrades")]
    public int upgradeCost = 50;

    public List<EmployeeWorker> employees = new List<EmployeeWorker>();

    public EmployeeWorker HireEmployee()
    {
        if (employeePrefab == null || employeeSpawnPoint == null)
            return null;

        if (employees.Count >= maxEmployees)
            return null;

        Vector3 spawnPosition = employeeSpawnPoint.position + Vector3.right * employees.Count * spawnSpacing;
        GameObject employeeObject = Instantiate(employeePrefab, spawnPosition, Quaternion.identity);
        employeeObject.name = $"Employee_{employees.Count + 1}";
        employeeObject.tag = "Employee";

        EmployeeWorker worker = employeeObject.GetComponent<EmployeeWorker>();
        if (worker == null)
            worker = employeeObject.AddComponent<EmployeeWorker>();

        worker.Initialize();
        employees.Add(worker);
        return worker;
    }

    public void UnlockEmployee(int employeeIndex)
    {
        if (employees.Count >= maxEmployees)
        {
            Debug.LogWarning($"[EmployeeManager] Cannot unlock employee {employeeIndex}: maxEmployees reached ({maxEmployees}).");
            return;
        }

        HireEmployee();
    }

    public bool UpgradeEmployee(EmployeeWorker worker)
    {
        if (worker == null)
            return false;

        if (EconomyManager.Instance == null)
            return false;

        if (!EconomyManager.Instance.SpendCash(upgradeCost))
            return false;

        worker.Upgrade();
        return true;
    }
}
