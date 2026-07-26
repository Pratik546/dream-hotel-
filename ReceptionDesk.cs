using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ReceptionDesk : MonoBehaviour
{
    [Header("Reception Settings")]
    public float serviceTime = 2f;
    public TextMesh statusText;

    private bool playerInside;
    private bool guestInside;
    private float activeTime;

    private void Awake()
    {
        if (statusText != null)
            statusText.text = "Reception\nWaiting";
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInside = true;

        if (other.CompareTag("Guest"))
            guestInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInside = false;

        if (other.CompareTag("Guest"))
            guestInside = false;
    }

    private void Update()
    {
        if (playerInside && guestInside)
        {
            activeTime += Time.deltaTime;
            if (statusText != null)
                statusText.text = $"Reception\nServing {activeTime:F1}s";

            if (activeTime >= serviceTime)
            {
                activeTime = 0f;
                if (statusText != null)
                    statusText.text = "Reception\nServed";
            }
        }
        else
        {
            if (statusText != null)
                statusText.text = "Reception\nWaiting";

            activeTime = 0f;
        }
    }
}
