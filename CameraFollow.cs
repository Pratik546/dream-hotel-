using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    public Vector3 offset = new Vector3(0f, 28f, -24f);
    public Vector3 fixedEulerAngles = new Vector3(50f, 45f, 0f);

    public float followSpeed = 5f;

    private void Start()
    {
        transform.rotation = Quaternion.Euler(fixedEulerAngles);
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = target.position + offset;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            followSpeed * Time.deltaTime
        );

        transform.rotation = Quaternion.Euler(fixedEulerAngles);
    }
}