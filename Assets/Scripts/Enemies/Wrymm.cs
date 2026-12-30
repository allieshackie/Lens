using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Splines;

// TODO:  Weakpoint and Stagger, 1 bullet in weakpoint to die
// Speed adjustment if crippled
// Shooting legs/body should be easier
// Should crit spot should be harder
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
    [SerializeField] private float _pounceHeight = 4f;

    [Header("Weakpoint")]
    [SerializeField] protected Collider _weakpointCollider;
    [SerializeField] protected Collider[] _bodyColliders; // colliders on body areas that will cripple enemy if shot

    private WrymmState _state = WrymmState.Idle;

    // Treespline could have a parent class like "EnemySpawn" that, if it exists,
    // it means we wait to activate the nav mesh agent until the enemy finishes "emerging"
    private TreeSpline _treeSplineSpawn;
    private float _jumpDecisionCooldown = 0f;
    private float _attackEndTime;

    private Vector3 _pounceStart;
    private Vector3 _pounceEnd;
    private float _pounceTiming;

    private float _moveSpeed;
    private bool _crippled = false;

    protected override void Start()
    {
        base.Start();
        _moveSpeed = _agent.speed;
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

        if (state == WrymmState.AttackingPlayer || state == WrymmState.PounceAttack)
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
            _attackEndTime = Time.time + _attackDuration;
            BeginAttack(WrymmState.AttackingPlayer);
            return;
        }

        if (distanceToPlayer <= _pounceDistance && _jumpDecisionCooldown <= 0f)
        {
            _jumpDecisionCooldown = Random.Range(0.4f, 3f);
            if (Random.value < 0.5f && TryBeginPounce(playerPosition))
            {
                return;
            }
        }

        _agent.SetDestination(playerPosition);
    }

    private void BeginAttack(WrymmState state)
    {
        _agent.ResetPath();
        SetState(state);
    }

    private bool TryBeginPounce(Vector3 playerPosition)
    {
        // Check if on navmesh link, if pounce pos can be calc, if within pouncing distance, and if pounce pos is still on navmesh
        if (_agent.isOnOffMeshLink ||
            !NavMesh.SamplePosition(playerPosition, out NavMeshHit landing, _agent.height, _agent.areaMask) ||
            Vector3.Distance(transform.position, landing.position) > _pounceDistance ||
            NavMesh.Raycast(_agent.nextPosition, landing.position, out _, _agent.areaMask))
        {
            return false;
        }

        _pounceStart = transform.position;
        _pounceEnd = landing.position;
        _pounceTiming = 0f;

        Vector3 direction = _pounceEnd - _pounceStart;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        BeginAttack(WrymmState.PounceAttack);
        _agent.updatePosition = false;
        return true;
    }

    private void UpdatePounce()
    {
        _pounceTiming += Time.deltaTime;
        float progress = Mathf.Clamp01(_pounceTiming / Mathf.Max(0.01f, _pounceDuration));
        // Mult by 4, make sure pounce is at max height half way through the pounce timing
        float height = 4f * _pounceHeight * progress * (1f - progress);
        transform.position = Vector3.Lerp(_pounceStart, _pounceEnd, progress) + Vector3.up * height;

        if (progress < 1f)
        {
            return;
        }

        bool landed = _agent.isOnNavMesh && _agent.Warp(_pounceEnd);
        if (!landed)
        {
            transform.position = _pounceStart;
        }

        _agent.updatePosition = true;
        FinishAttack(landed);
    }

    private void UpdateAttack()
    {
        if (Time.time >= _attackEndTime)
        {
            FinishAttack();
        }
    }

    private void FinishAttack(bool checkHit = true)
    {
        SetState(WrymmState.Chasing);
        if (checkHit && _player != null &&
            Vector3.Distance(transform.position, _player.transform.position) <= _attackDistance &&
            _player.TryGetComponent(out Health health))
        {
            health.TakeHit(false);
        }
    }

    private void OnDisable()
    {
        if (_state == WrymmState.PounceAttack)
        {
            transform.position = _pounceStart;
            _agent.updatePosition = true;
            SetState(WrymmState.Chasing);
        }
    }

    public override void TakeHit(Collider hitCollider)
    {
        // Don't call base.TakeHit(), we want this logic to completely override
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
                UpdateAttack();
                break;
            case WrymmState.PounceAttack:
                UpdatePounce();
                break;
            default:
                break;
        }

        base.Update();
    }
}
