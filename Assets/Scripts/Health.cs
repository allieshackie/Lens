using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private int _health;
    [SerializeField] private bool _immortal = false;
    [SerializeField] protected Animator _animator;
    [SerializeField] private bool _showHealth = false;

    public event Action OnHit;
    public event Action OnDeath;

    private Reticle _reticle;

    private bool _dying = false;

    void Start()
    {
        if (_showHealth)
        {
            _reticle = FindAnyObjectByType<Reticle>();
            _reticle.SetHealthText($"{_health}");
        }
    }

    public void TakeHit(bool instantKill)
    {
        if (_dying || _immortal)
        {
            return; 
        }

        if (instantKill)
        {
            _health = 0;
        }
        else
        {
            _health--;
        }

        if (_showHealth)
        {
            _reticle.SetHealthText($"{_health}");
        }
        
        _animator.SetTrigger("IsAttacked");

        OnHit?.Invoke();

        if (_health <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        _dying = true;
        OnDeath?.Invoke();

        Destroy(gameObject);
    }
}
