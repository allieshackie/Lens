using UnityEngine;

public class AmmoPickup : IInteraction
{
    [SerializeField] private int _amount = 4;
    private bool TryPickup(Collider other)
    {
        PlayerAttack playerAttack = other.GetComponentInParent<PlayerAttack>();
        return playerAttack != null && playerAttack.AddAmmo(_amount);
    }

    private void OnTriggerEnter(Collider other)
    {
        // If the player's ammo is full, it'll leave pickup 
        if (TryPickup(other))
        {
            Destroy(gameObject);
        }
    }
}
