using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class PizzaPickupZone : MonoBehaviour
{
    public PizzaOutputStack machineOutputStack;
    public float pickupInterval = 0.08f;
    public float transferDuration = 0.12f;
    public bool animateTransfer = true;
    public bool pickupInProgress;

    private float timer;

    private void Awake()
    {
        BoxCollider trigger = GetComponent<BoxCollider>();
        trigger.isTrigger = true;

        if (machineOutputStack == null)
            machineOutputStack = GetComponentInParent<PizzaOutputStack>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (pickupInProgress)
            return;

        PlayerPizzaStack playerStack = other.GetComponentInParent<PlayerPizzaStack>();
        if (playerStack == null)
            playerStack = other.GetComponentInChildren<PlayerPizzaStack>();

        if (playerStack == null)
            return;

        if (!playerStack.CanAddPizza())
        {
            Debug.Log("[PizzaPickupZone] Player stack full.", this);
            timer = 0f;
            return;
        }

        if (machineOutputStack == null || !machineOutputStack.HasPizza())
        {
            Debug.Log("[PizzaPickupZone] No pizza available.", this);
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer < pickupInterval)
            return;

        timer = 0f;
        StartCoroutine(PickupRoutine(playerStack));
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerPizzaStack>() != null)
            timer = 0f;
    }

    private IEnumerator PickupRoutine(PlayerPizzaStack playerStack)
    {
        pickupInProgress = true;

        GameObject pizza = machineOutputStack.RemoveTopPizza();
        if (pizza == null)
        {
            Debug.Log("[PizzaPickupZone] No pizza available.", this);
            pickupInProgress = false;
            yield break;
        }

        Debug.Log("[PizzaPickupZone] Removed pizza from machine output.", this);

        if (animateTransfer)
            yield return MovePizzaToPlayer(pizza, playerStack.HandStackOrigin);

        playerStack.AddExistingPizza(pizza);
        Debug.Log("[PizzaPickupZone] Existing pizza transferred to player.", this);

        pickupInProgress = false;
    }

    private IEnumerator MovePizzaToPlayer(GameObject pizza, Transform target)
    {
        if (pizza == null || target == null)
            yield break;

        Vector3 start = pizza.transform.position;
        Quaternion startRotation = pizza.transform.rotation;
        float moveTimer = 0f;
        float duration = Mathf.Max(0.01f, transferDuration);

        while (moveTimer < duration && pizza != null)
        {
            moveTimer += Time.deltaTime;
            float t = Mathf.Clamp01(moveTimer / duration);
            pizza.transform.position = Vector3.Lerp(start, target.position, t);
            pizza.transform.rotation = Quaternion.Slerp(startRotation, target.rotation, t);
            yield return null;
        }
    }
}
