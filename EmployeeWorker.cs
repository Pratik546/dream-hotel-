using UnityEngine;

public class EmployeeWorker : MonoBehaviour
{
    [Header("Employee Stats")]
    public int level = 1;
    public float moveSpeed = 2f;
    public int carryCapacity = 1;
    public float workSpeed = 1f;

    [Header("Runtime")]
    public string currentTask = "Idle";

    public void Initialize()
    {
        level = 1;
        moveSpeed = 2f;
        carryCapacity = 1;
        workSpeed = 1f;
        currentTask = "Idle";
    }

    public void Upgrade()
    {
        level++;
        moveSpeed += 0.75f;
        carryCapacity += 1;
        workSpeed += 0.35f;
    }

    public void PerformWork()
    {
        currentTask = "Working";
        Debug.Log($"Employee {name} is working with speed {workSpeed}.");
    }
}
