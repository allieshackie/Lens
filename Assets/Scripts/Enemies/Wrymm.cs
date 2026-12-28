using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Splines;

public class Wrymm : Enemy
{
    public enum WrymmState
    {
        Idle,
        Spawn,
        Waiting,
        Chasing,
        Dodging,
        AttackingPlayer,
        PounceAttack
    }

    [Header("Attacking")]
    [SerializeField] private float _attackDuration = 2f;
    [SerializeField] private float _playerTargetCooldown = 2f;

    [Header("Pounce")]
    [SerializeField] private float _pounceDistance = 5f;
    [SerializeField] private float _pounceDuration = 0.5f;
    
    private WrymmState _state = WrymmState.Idle;

    // Treespline could have a parent class like "EnemySpawn" that, if it exists,
    // it means we wait to activate the nav mesh agent until the enemy finishes "emerging"
    private TreeSpline _treeSplineSpawn;
    private float _jumpDecisionCooldown = 0f;
    private float _attackEndTime;

    protected override void Start()
    {
        base.Start();
    }

    public override void SpawnInit()
    {
        SetState(WrymmState.Chasing);
        _agent = GetComponent<NavMeshAgent>();
        _agent.enabled = true;
    }

    public void Init(SplineContainer spline)
    {
        if (TryGetComponent(out _treeSplineSpawn))
        {
            _treeSplineSpawn.OnComplete += SpawnComplete;
            _treeSplineSpawn.Init(spline);
        }
    }

    private void SetState(WrymmState state)
    {
        _state = state;

        if (state == WrymmState.AttackingPlayer)
        {
            _animator.SetTrigger("IsAttacking");
        }
    }

    private void SpawnComplete()
    {
        _agent.enabled = true;
        SetState(WrymmState.Chasing);
    }

    private void ChasePlayer()
    {
        if (_player == null || !_agent.isOnNavMesh)
        {
            return;
        }

        Vector3 playerPosition = _player.transform.position;
        float distanceToPlayer = Vector3.Distance(transform.position, playerPosition);
        _jumpDecisionCooldown -= Time.deltaTime;

        if (distanceToPlayer <= _attackDistance)
        {
            BeginAttack(WrymmState.AttackingPlayer, _attackDuration);
            return;
        }

        if (distanceToPlayer <= _pounceDistance && _jumpDecisionCooldown <= 0f)
        {
            _jumpDecisionCooldown = Random.Range(0.4f, 3f);
            if (Random.value < 0.5f)
            {
                BeginAttack(WrymmState.PounceAttack, _pounceDuration);
                return;
            }
        }

        _agent.SetDestination(playerPosition);
    }

    private void BeginAttack(WrymmState state, float duration)
    {
        _agent.ResetPath();
        _attackEndTime = Time.time + duration;
        SetState(state);

        if (_player.TryGetComponent(out Health health))
        {
            health.TakeHit();
        }
    }

    private void UpdateAttack()
    {
        if (Time.time >= _attackEndTime)
        {
            SetState(WrymmState.Chasing);
        }
    }

    override protected void Update()
    {
        switch(_state)
        {
            case WrymmState.Spawn:
                break;
            case WrymmState.Waiting:
                break;
            case WrymmState.Chasing:
                ChasePlayer();
                break;
            case WrymmState.Dodging:
                break;
            case WrymmState.AttackingPlayer:
            case WrymmState.PounceAttack:
                UpdateAttack();
                break;
            default:
                break;
        }

        base.Update();
    }
}
