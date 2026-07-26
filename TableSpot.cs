using UnityEngine;

public class TableSpot : MonoBehaviour
{
    [Header("Table Spot")]
    public Transform seatPoint;

    public bool IsOccupied { get; private set; }

    public void Reserve()
    {
        IsOccupied = true;
    }

    public void Release()
    {
        IsOccupied = false;
    }
}
