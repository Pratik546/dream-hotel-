using System.Collections.Generic;
using UnityEngine;

public class TableManager : MonoBehaviour
{
    public static TableManager Instance { get; private set; }

    [Header("Table Setup")]
    public List<Seat> seats = new List<Seat>();
    public List<TableSeat> legacyTableSeats = new List<TableSeat>(); // For backward compatibility
    public GameObject cashPrefab;
    public int defaultCashAmount = 20;
    public bool debugLogs = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DiscoverSeats();
    }

    private void DiscoverSeats()
    {
        // Try to find new Seat components first
        if (seats.Count == 0)
            seats.AddRange(FindObjectsByType<Seat>(FindObjectsSortMode.None));

        // Also auto-discover legacy TableSeat for backward compatibility
        if (legacyTableSeats.Count == 0)
            legacyTableSeats.AddRange(FindObjectsByType<TableSeat>(FindObjectsSortMode.None));

        if (debugLogs && seats.Count > 0)
            Debug.Log($"[TableManager] Discovered {seats.Count} seats and {legacyTableSeats.Count} legacy table seats.");
    }

    /// <summary>Checks if at least one seat (new or legacy) is free without reserving it.</summary>
    public bool HasAvailableSeat()
    {
        RefreshSeatsIfNeeded();

        foreach (Seat seat in seats)
        {
            if (seat != null && seat.IsFree)
                return true;
        }

        foreach (TableSeat tableSeat in legacyTableSeats)
        {
            if (tableSeat != null && !tableSeat.isOccupied && !tableSeat.isLocked)
                return true;
        }

        return false;
    }

    /// <summary>Returns the first available seat across all tables (new system).</summary>
    public Seat GetAvailableSeat()
    {
        RefreshSeatsIfNeeded();

        foreach (Seat seat in seats)
        {
            if (seat != null && seat.IsFree)
            {
                if (debugLogs)
                    Debug.Log($"[TableManager] Found available seat: {seat.gameObject.name}", seat);
                return seat;
            }
        }

        if (debugLogs)
            Debug.Log("[TableManager] No available seats found.", this);
        return null;
    }

    private Seat GetNearestFreeSeat(Vector3 position)
    {
        RefreshSeatsIfNeeded();

        Seat nearest = null;
        float bestDist = float.MaxValue;

        foreach (Seat seat in seats)
        {
            if (seat == null || !seat.IsFree)
                continue;

            Vector3 point = seat.SeatPoint != null ? seat.SeatPoint.position : seat.transform.position;
            float dist = position == Vector3.zero ? 0f : Vector3.Distance(position, point);
            if (dist < bestDist)
            {
                bestDist = dist;
                nearest = seat;
            }
        }

        return nearest;
    }

    /// <summary>Try to reserve the nearest free seat for the customer (new system).</summary>
    public Seat GetAvailableSeat(CustomerAI customer)
    {
        RefreshSeatsIfNeeded();

        if (customer == null)
            return null;

        Seat nearest = null;
        float bestDist = float.MaxValue;
        Vector3 myPos = customer.transform.position;

        foreach (Seat seat in seats)
        {
            if (seat == null || !seat.IsFree)
                continue;

            Vector3 point = seat.SeatPoint != null ? seat.SeatPoint.position : seat.transform.position;
            float dist = Vector3.Distance(myPos, point);
            if (dist < bestDist)
            {
                bestDist = dist;
                nearest = seat;
            }
        }

        if (nearest != null && nearest.Reserve(customer))
        {
            if (debugLogs)
                Debug.Log($"[TableManager] Reserved nearest seat {nearest.gameObject.name} for {customer.name}", this);
            return nearest;
        }

        if (debugLogs)
            Debug.Log($"[TableManager] Could not reserve seat for {customer?.name ?? "unknown"}", this);
        return null;
    }

    /// <summary>Try to reserve a legacy table seat when Seat objects are not used.</summary>
    public TableSeat GetAvailableLegacySeat(CustomerAI customer)
    {
        RefreshSeatsIfNeeded();

        foreach (TableSeat tableSeat in legacyTableSeats)
        {
            if (tableSeat != null && tableSeat.Reserve(customer))
                return tableSeat;
        }

        if (debugLogs)
            Debug.Log($"[TableManager] Could not reserve legacy table seat for {customer.name}", this);
        return null;
    }

    // Legacy API for backward compatibility with old TableSeat system
    public TableSeat GetFreeSeat()
    {
        RefreshSeatsIfNeeded();

        foreach (TableSeat tableSeat in legacyTableSeats)
        {
            if (tableSeat != null && !tableSeat.isOccupied && !tableSeat.isLocked)
                return tableSeat;
        }

        return null;
    }

    public int GetSeatCount()
    {
        RefreshSeatsIfNeeded();
        return seats.Count + legacyTableSeats.Count;
    }

    public int GetOccupiedCount()
    {
        RefreshSeatsIfNeeded();
        int count = 0;
        foreach (Seat seat in seats)
        {
            if (seat != null && (seat.IsOccupied || seat.IsReserved))
                count++;
        }
        foreach (TableSeat tableSeat in legacyTableSeats)
        {
            if (tableSeat != null && tableSeat.isOccupied)
                count++;
        }
        return count;
    }

    // Legacy API for backward compatibility
    public TableSeat GetFreeSeat(CustomerAI customer)
    {
        RefreshSeatsIfNeeded();

        foreach (TableSeat tableSeat in legacyTableSeats)
        {
            if (tableSeat != null && tableSeat.Reserve(customer))
                return tableSeat;
        }

        return null;
    }

    private void RefreshSeatsIfNeeded()
    {
        seats.RemoveAll(seat => seat == null);
        legacyTableSeats.RemoveAll(seat => seat == null);

        if (seats.Count == 0)
            DiscoverSeats();
    }
}
