using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CashPickup : MonoBehaviour
{
    public int cashAmount = 20;
    public float collectDuration = 0.25f;
    public AudioClip pickupSound;
    public AudioSource audioSource;

    private bool isCollecting;

    private void Start()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (isCollecting)
            return;

        StartCoroutine(CollectRoutine(other.transform));
    }

    private IEnumerator CollectRoutine(Transform player)
    {
        isCollecting = true;

        Collider col = GetComponent<Collider>();
        if (col != null)
            col.enabled = false;

        if (EconomyManager.Instance != null)
            EconomyManager.Instance.AddCash(cashAmount);

        if (pickupSound != null)
        {
            if (audioSource != null)
                audioSource.PlayOneShot(pickupSound);
            else
                AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        }

        Vector3 start = transform.position;
        Vector3 startScale = transform.localScale;
        float timer = 0f;

        while (timer < collectDuration && player != null)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / collectDuration);
            transform.position = Vector3.Lerp(start, player.position + Vector3.up, t);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            yield return null;
        }

        Destroy(gameObject);
    }
}
