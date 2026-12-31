using UnityEngine;

public class PlayerAnimationEventController : MonoBehaviour
{
    [SerializeField] private PlayerAttack _playerAttack;

    public void PlayerShoot() {
        Debug.Log("[Animation Event] PlayerShoot");
        _playerAttack.OnPlayerShoot();
    }
}
