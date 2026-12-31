using System;
using UnityEngine;
using UnityEngine.AI;

public class Angler : Enemy
{
    public enum AnglerState
    {
        FindTrees,
        Approach,
        Summoning,
        Idle,
        Attack,
    };

    [SerializeField] private float _summoningTime;
    [SerializeField] private float _summonRange;

    [SerializeField] private Collider _lightCollider;
    [SerializeField] private Light _light;

    private AnglerState _state;
    private float _timer;

    private bool _canSummon = true;

    private Transform _targetDestination;

    // private void OnDrawGizmosSelected()
    // {
    //     Gizmos.color = Color.yellow;
    //     Gizmos.DrawWireSphere(transform.position, _summonRange);
    // }

    override protected void Start()
    {
        base.Start();
        SetState(AnglerState.FindTrees);
    }

    private void SetState(AnglerState state)
    {
        _state = state;
        if (_state == AnglerState.FindTrees)
        {
            FindTree();
        }
    }

    private void FindTree()
    {
        TreeSpawner[] items = FindObjectsByType<TreeSpawner>();
        float distance = float.MaxValue;
        bool findTrees = false;
        foreach(TreeSpawner item in items)
        {
            float newDistance = Vector3.Distance(transform.position, item.transform.position);
            if (newDistance < distance)
            {
                distance = newDistance;
                _targetDestination = item.transform;
                findTrees = true;
            }
        }

        if (findTrees)
        {
            _agent.SetDestination(_targetDestination.position);
            SetState(AnglerState.Approach);
        }
        else
        {
            SetState(AnglerState.Attack);
        }
    }

    void GoToTree()
    {
        if (_agent.remainingDistance <= _attackDistance && !_agent.pathPending && _agent.pathStatus == NavMeshPathStatus.PathComplete)
        {
            // turn to face player? 
            SetState(AnglerState.Summoning);
            _timer = _summoningTime;
            _animator.SetBool("IsLuring", true);   
        }
    }

    void Summoning()
    {
        if (!_canSummon)
        {
            SetState(AnglerState.Attack);
            _animator.SetBool("IsLuring", false);
            return;
        }
        _timer -= Time.deltaTime;
        if (_timer <= 0.0f)
        {
            _animator.SetBool("IsLuring", false);
            Collider[] hitColliders = Physics.OverlapSphere(transform.position, _summonRange);
            foreach (Collider col in hitColliders)
            {
                if (col.TryGetComponent(out TreeSpawner treeSpawner))
                {
                    treeSpawner.SpawnEnemy(UnityEngine.Random.Range(.5f, 2f));
                }
            }
            SetState(AnglerState.Idle);
        }
    }

    public override void TakeHit(Collider hitCollider)
    {
        Health health = GetComponent<Health>();
        if(health)
        {
            health.TakeHit(false);
            
            if (hitCollider == _lightCollider)
            {
                _light.enabled = false;
                _canSummon = false;
            }
        }
    }

    override protected void Update()
    {
        switch(_state)
        {
            case AnglerState.Approach:
                GoToTree();
                break;
            case AnglerState.Summoning:
                Summoning();
                break;
            default:
                break;
        }

        base.Update();
    }
    
}
