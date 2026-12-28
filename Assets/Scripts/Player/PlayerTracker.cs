using UnityEngine;

public class PlayerTracker : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;

    private void Update()
    {
        transform.position = playerTransform.position;
    }
}
