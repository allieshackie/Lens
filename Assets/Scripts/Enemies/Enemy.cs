using UnityEngine;
using System;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{   
    [SerializeField] protected float _attackDistance = 2f;
    [SerializeField] protected Animator _animator;

    protected NavMeshAgent _agent;
    protected GameObject _player;

    virtual public void SpawnInit()
    {
        
    }

    virtual protected void Start()
    {
        _agent = GetComponent<NavMeshAgent>();
        _player = GameObject.FindWithTag("Player");
    }

    virtual protected void Update()
    {
        _animator.SetFloat("Velocity", _agent.velocity.magnitude);
    }

    virtual public void TakeHit(Collider hitCollider)
    {
        Health health = GetComponent<Health>();
        if(health)
        {
            health.TakeHit(false);
        }
    }
}
