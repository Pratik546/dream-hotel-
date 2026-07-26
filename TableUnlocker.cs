using UnityEngine;

/// <summary>
/// Attach to a table root or manager; configure `targets` with `TableSeat` or `Seat` components.
/// Call `UnlockTables()` from a UI button or gameplay event to spend cash and unlock them.
/// </summary>
public class TableUnlocker : MonoBehaviour
{
    public int unlockCost = 50;
    public bool debugLogs = true;

    // Assign either Seat or TableSeat components in inspector
    public Seat[] seatsToUnlock;
    public TableSeat[] legacySeatsToUnlock;

    public void UnlockTables()
    {
        if (!CanAfford())
        {
            if (debugLogs)
                Debug.Log("[TableUnlocker] Not enough cash to unlock table(s).", this);
            return;
        }

        if (EconomyManager.Instance != null)
            EconomyManager.Instance.SpendCash(unlockCost);

        foreach (var s in seatsToUnlock)
        {
            if (s != null)
                s.Unlock();
        }

        foreach (var ls in legacySeatsToUnlock)
        {
            if (ls != null)
                ls.Unlock();
        }

        if (debugLogs)
            Debug.Log("[TableUnlocker] Tables unlocked.", this);
    }

    private bool CanAfford()
    {
        if (unlockCost <= 0) return true;
        if (EconomyManager.Instance == null) return false;
        return EconomyManager.Instance.CanSpend(unlockCost);
    }
}
