using UnityEngine;

[DefaultExecutionOrder(-10)]
public class PlayerTracker : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;

    private void LateUpdate()
    {
        Quaternion yaw = Quaternion.Euler(0f, playerTransform.eulerAngles.y, 0f);
        transform.SetPositionAndRotation(playerTransform.position, yaw);
    }
}
