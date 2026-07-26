using System.Collections.Generic;
using UnityEngine;

public class StackManager : MonoBehaviour
{
    [Header("Stack Settings")]
    public int maxStack = 5;
    public Transform stackPoint;
    public GameObject platePrefab;

    private readonly List<GameObject> stackedPlates = new List<GameObject>();

    public int CurrentStack => stackedPlates.Count;

    public bool TryAddPlate()
    {
        if (platePrefab == null || stackPoint == null)
            return false;

        if (CurrentStack >= maxStack)
            return false;

        GameObject plate = Instantiate(platePrefab, stackPoint);
        plate.transform.localPosition = Vector3.up * (0.12f * CurrentStack);
        plate.transform.localRotation = Quaternion.identity;
        plate.SetActive(true);
        stackedPlates.Add(plate);
        return true;
    }

    public bool TryRemovePlate()
    {
        if (CurrentStack == 0)
            return false;

        GameObject plate = stackedPlates[CurrentStack - 1];
        stackedPlates.RemoveAt(CurrentStack - 1);
        Destroy(plate);
        return true;
    }
}
