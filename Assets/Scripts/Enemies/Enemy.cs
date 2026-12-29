using UnityEngine;
using System;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{   
    [SerializeField] protected float _attackDistance = 2f;
    [SerializeField] protected Animator _animator;
    [SerializeField] protected Collider _weakpointCollider;
    [SerializeField] protected Collider[] _bodyColliders; // colliders on body areas that will cripple enemy if shot

    protected NavMeshAgent _agent;
    protected GameObject _player;

    private float _moveSpeed;
    private bool _crippled = false;

    virtual public void SpawnInit()
    {
        
    }

    virtual protected void Start()
    {
        _agent = GetComponent<NavMeshAgent>();
        _player = GameObject.FindWithTag("Player");
        _moveSpeed = _agent.speed;
    }

    virtual protected void Update()
    {
        _animator.SetFloat("Velocity", _agent.velocity.magnitude);
    }

    public void TakeHit(Collider hitCollider)
    {
        Health health = GetComponent<Health>();
        if(health)
        {
            health.TakeHit(hitCollider == _weakpointCollider);
            if (!_crippled)
            {   
                foreach(Collider collider in _bodyColliders)
                {
                    if (hitCollider == collider)
                    {
                        _crippled = true;
                        _agent.speed = _moveSpeed / 4;
                        return;
                    }
                }
            }
            else
            {
                _agent.speed = _moveSpeed / 2;
            }
        }
    }
}
