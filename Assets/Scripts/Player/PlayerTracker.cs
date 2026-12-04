using UnityEngine;

public class PlayerTracker : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;

    private void Update()
    {
        this.transform.position = playerTransform.position;
    }
}
