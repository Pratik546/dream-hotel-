using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class TablePizzaDropZone : MonoBehaviour
{
    // BoxCollider must be IsTrigger ON and large enough to touch the Player CharacterController.
    // Reference the table root TablePizzaStack in Inspector.
    public TablePizzaStack tablePizzaStack;
    public float placeDelay = 0.15f;
    public bool debugLogs;

    private float timer;

    private void Awake()
    {
        BoxCollider trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;

        if (tablePizzaStack == null)
            tablePizzaStack = GetComponentInParent<TablePizzaStack>();
    }

    private void OnTriggerStay(Collider other)
    {
        PlayerPizzaStack playerStack = other.GetComponentInParent<PlayerPizzaStack>();
        if (playerStack == null)
            playerStack = other.GetComponentInChildren<PlayerPizzaStack>();

        if (playerStack == null)
        {
            if (debugLogs && other.CompareTag("Player"))
                Debug.Log("[TablePizzaDropZone] PlayerPizzaStack NOT found on: " + other.name, this);

            return;
        }

        if (debugLogs)
            Debug.Log("[TablePizzaDropZone] Player found. Pizza count = " + playerStack.Count, this);

        if (!playerStack.HasPizza())
            return;

        timer += Time.deltaTime;

        if (timer >= placeDelay)
        {
            bool placed = tablePizzaStack != null && tablePizzaStack.PlacePizzaFromPlayer(playerStack);
            if (debugLogs)
                Debug.Log("[TablePizzaDropZone] Place result = " + placed, this);

            timer = 0f;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        timer = 0f;
    }
}
