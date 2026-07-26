using UnityEngine;

/// <summary>
/// Represents a single seat at a table. Each table has 2+ Seat objects.
/// Seats are distinct from tables — a table is full only when all its seats are occupied or reserved.
/// </summary>
public class Seat : MonoBehaviour
{
    [Header("Seat Setup")]
    [SerializeField] private Transform seatPoint; // Where customer stands/sits
    [SerializeField] private int seatNumber = 0; // Displayed in editor gizmos

    [Header("Runtime Indicators")]
    [SerializeField] private bool showRuntimeIndicator = true;
    [SerializeField] private float indicatorHeight = 1.5f;
    [SerializeField] private float indicatorScale = 0.3f;

    [Header("Locking")]
    [SerializeField] private bool locked = false;

    private bool occupied;
    private bool reserved;
    private CustomerAI reservingCustomer;
    private CustomerAI occupyingCustomer;
    private GameObject runtimeIndicator;
    private SpriteRenderer runtimeIndicatorRenderer;

    public bool IsOccupied => occupied;
    public bool IsReserved => reserved;
    public bool IsLocked => locked;
    public bool IsFree => !occupied && !reserved && !locked;
    public CustomerAI OccupyingCustomer => occupyingCustomer;
    public CustomerAI ReservingCustomer => reservingCustomer;
    public Transform SeatPoint => seatPoint;

    private void OnValidate()
    {
        if (seatPoint == null && transform.childCount > 0)
        {
            seatPoint = transform.GetChild(0);
        }

        // Auto-assign seat number based on sibling index if not set
        if (seatNumber == 0)
            seatNumber = transform.GetSiblingIndex();
    }

    private void Start()
    {
        if (showRuntimeIndicator)
            CreateRuntimeIndicator();
    }

    private void Update()
    {
        UpdateRuntimeIndicator();

        // Auto-release if the customer that reserved/occupied us was destroyed externally
        if (reserved && reservingCustomer == null)
        {
            reserved = false;
        }
        if (occupied && occupyingCustomer == null)
        {
            occupied = false;
        }
    }

    private void CreateRuntimeIndicator()
    {
        if (runtimeIndicator != null)
            return;

        GameObject go = new GameObject($"SeatIndicator_{seatNumber}");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * indicatorHeight;

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.color = new Color(1f, 1f, 1f, 0.3f);

        // Create a simple circle sprite programmatically
        Texture2D circleTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color[] colors = new Color[64 * 64];
        for (int i = 0; i < colors.Length; i++) colors[i] = Color.clear;

        Vector2 center = Vector2.one * 32f;
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                if (dist <= 30f && dist >= 28f)
                {
                    colors[y * 64 + x] = Color.white;
                }
            }
        }
        circleTex.SetPixels(colors);
        circleTex.Apply();

        Sprite sprite = Sprite.Create(circleTex, new Rect(0, 0, 64, 64), Vector2.one * 0.5f);
        renderer.sprite = sprite;

        go.transform.localScale = Vector3.one * indicatorScale;
        runtimeIndicator = go;
        runtimeIndicatorRenderer = renderer;
    }

    private void UpdateRuntimeIndicator()
    {
        if (runtimeIndicatorRenderer == null)
            return;

        // Gray = locked, Green = available, Yellow = reserved, Red = occupied
        if (IsLocked)
            runtimeIndicatorRenderer.color = new Color(0.5f, 0.5f, 0.5f, 0.3f);
        else if (IsFree)
            runtimeIndicatorRenderer.color = new Color(0f, 1f, 0f, 0.3f);
        else if (IsReserved)
            runtimeIndicatorRenderer.color = new Color(1f, 1f, 0f, 0.3f);
        else if (IsOccupied)
            runtimeIndicatorRenderer.color = new Color(1f, 0f, 0f, 0.3f);
    }

    /// <summary>Try to reserve this seat for a customer.</summary>
    public bool Reserve(CustomerAI customer)
    {
        if (customer == null || IsLocked)
            return false;

        if (reserved)
            return reservingCustomer == customer;

        if (occupied)
            return false;

        reserved = true;
        reservingCustomer = customer;

        if (customer.debugLogs)
            Debug.Log($"[Seat] {customer.name} reserved {gameObject.name}", this);
        
        return true;
    }

    /// <summary>Occupy the seat (customer now sitting/eating).</summary>
    public void Occupy(CustomerAI customer)
    {
        // If was reserved, clear that state
        if (reserved && reservingCustomer == customer)
        {
            reserved = false;
            reservingCustomer = null;
        }

        occupied = true;
        occupyingCustomer = customer;
        
        if (customer && customer.debugLogs)
            Debug.Log($"[Seat] {customer.name} sitting on {gameObject.name}", this);
    }

    /// <summary>Free the seat completely (customer leaves).</summary>
    public void Free(CustomerAI customer = null)
    {
        if (occupyingCustomer != null && occupyingCustomer != customer)
            return; // Wrong customer trying to free

        occupied = false;
        occupyingCustomer = null;
        reserved = false;
        reservingCustomer = null;
        
        if (customer && customer.debugLogs)
            Debug.Log($"[Seat] {customer.name} freed {gameObject.name}", this);
    }

    /// <summary>
    /// Unconditionally clears the seat regardless of who reserved/occupies it.
    /// Use when the customer is being destroyed and may not own the seat cleanly.
    /// </summary>
    public void ForceRelease()
    {
        occupied = false;
        occupyingCustomer = null;
        reserved = false;
        reservingCustomer = null;
    }

    /// <summary>Lock this seat so it will not be reserved/used until unlocked.</summary>
    public void Lock()
    {
        locked = true;
    }

    /// <summary>Unlock this seat so it becomes available again.</summary>
    public void Unlock()
    {
        locked = false;
    }

    public override string ToString()
    {
        return $"Seat({gameObject.name}) - Occupied:{occupied} Reserved:{reserved}";
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        // Gizmo position
        Vector3 gizmoPos = seatPoint != null ? seatPoint.position : transform.position;
        
        // Determine color: Green (free), Yellow (reserved), Red (occupied)
        Color gizmoColor = Color.green;
        if (Application.isPlaying)
        {
            if (IsOccupied)
                gizmoColor = Color.red;
            else if (IsReserved)
                gizmoColor = Color.yellow;
        }

        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(gizmoPos, 0.2f);
        Gizmos.DrawSphere(gizmoPos, 0.15f);

        // Draw seat number label
        UnityEditor.Handles.Label(gizmoPos + Vector3.up * 0.4f, $"Seat {seatNumber}");
    }
#endif
}
