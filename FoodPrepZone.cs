using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class FoodPrepZone : MonoBehaviour
{
    [Header("Food Prep")]
    public StackManager playerStack;
    public GameObject platePrefab;
    public TextMesh hintText;

    private bool playerInside;
    private bool hasPlate;

    private void Awake()
    {
        if (playerStack == null)
            playerStack = FindFirstObjectByType<StackManager>();

        if (platePrefab == null && playerStack != null)
            platePrefab = playerStack.platePrefab;
    }

    private void Start()
    {
        if (playerStack == null)
            playerStack = FindFirstObjectByType<StackManager>();

        if (platePrefab == null && playerStack != null)
            platePrefab = playerStack.platePrefab;

        if (hintText != null)
            hintText.text = "Food Prep\nPress E";
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInside = false;
    }

    private void Update()
    {
        if (!playerInside)
            return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (playerStack != null)
                playerStack.TryAddPlate();
        }
    }
}
