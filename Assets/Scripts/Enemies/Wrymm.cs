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
        Wander,
        Spawn,
        Chasing,
        Dodging,
        AttackingPlayer,
        PounceAttack
    }

    [Header("Attacking")]
    [SerializeField] private float _attackDuration = 2f;
    [SerializeField] private float _minChaseDistance = 10f;

    [Header("Pounce")]
    [SerializeField] private float _minPounceDistance = 3f; // Don't pounce if wyrmm is right on top of player
    [SerializeField] private float _pounceDistance = 5f;
    [SerializeField] private float _pounceDuration = 0.5f;
    [SerializeField] private float _pounceHeight = 4f;

    [Header("Weakpoint")]
    [SerializeField] protected Collider _weakpointCollider;
    [SerializeField] protected Collider[] _bodyColliders; // colliders on body areas that will cripple enemy if shot

    [Header("Wander")]
    [SerializeField] private float _idleTime = 5;
    [SerializeField] private float _wanderTime = 10;
    [SerializeField] private float _wanderRadius = 5f;
    private bool _chooseWanderTarget = false;
    private float _currentStateTime;

    private WrymmState _state = WrymmState.Idle;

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

    public void Init(SplineContainer spline)
    {
        SetState(WrymmState.Spawn);
        if (TryGetComponent(out _treeSplineSpawn))
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.enabled = false;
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

        if (_state == WrymmState.Idle)
        {
            _currentStateTime = _idleTime;
        }
        else if (_state == WrymmState.Wander)
        {
            _currentStateTime = _wanderTime;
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
        Vector3 playerDirection = playerPosition - transform.position;
        float distanceToPlayer = playerDirection.magnitude;
        playerDirection.y = 0f;
        _jumpDecisionCooldown -= Time.deltaTime;

        if (distanceToPlayer >= _minPounceDistance &&
            distanceToPlayer <= _pounceDistance && 
            _jumpDecisionCooldown <= 0f)
        {
            _jumpDecisionCooldown = Random.Range(1f, 3f);
            if (Random.value < 0.5f && TryBeginPounce(playerPosition))
            {
                return;
            }
        }

        if (distanceToPlayer <= _attackDistance)
        {
            if (playerDirection.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(playerDirection);
            }

            _attackEndTime = Time.time + _attackDuration;
            BeginAttack(WrymmState.AttackingPlayer);
            return;
        }

        _agent.SetDestination(playerPosition);
    }

    private void BeginAttack(WrymmState state)
    {
        _agent.ResetPath();
        SetState(state);
    }

    private bool TryBeginPounce(Vector3 targetPosition)
    {
        CharacterController controller = _player.GetComponent<CharacterController>();
        if (controller)
        {
            // Set the position at the player's feet or else the navmesh sample position will be floating
            // and won't reigster as available
            targetPosition.y = controller.bounds.min.y;
        }
        if (_agent.isOnOffMeshLink ||
            !NavMesh.SamplePosition(targetPosition, out NavMeshHit landing, _agent.height, _agent.areaMask) ||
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
        SetState(WrymmState.Chasing);
        if (landed)
        {
            HitPlayer();
        }
    }

    private void UpdateAttack()
    {
        if (Time.time >= _attackEndTime)
        {
            HitPlayer();
            SetState(WrymmState.Chasing);
        }
    }

    private void HitPlayer()
    {
        if (_player == null)
        {
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, _player.transform.position);
        if (distanceToPlayer <= _attackDistance && _player.TryGetComponent(out Health health))
        {
            health.TakeHit(false);
        }
    }

    public override void TakeHit(Collider hitCollider)
    {
        if (_state == WrymmState.Idle || _state == WrymmState.Wander)
        {
            SetState(WrymmState.Chasing);
        }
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

    bool IsWithinChaseRange()
    {
        if (_player == null)
        {
            return false;
        }
        float distanceToPlayer = Vector3.Distance(transform.position, _player.transform.position);
        return distanceToPlayer <= _minChaseDistance;
    }

    void Idle()
    {
        if (IsWithinChaseRange())
        {
            SetState(WrymmState.Chasing);
        }
        else if (_currentStateTime <= 0)
        {
            SetState(WrymmState.Wander);
        }
    }

    void ChooseWanderTarget()
    {
        if (_state != WrymmState.Wander)
        {
            return;
        } 
        Vector2 circle = Random.insideUnitCircle * _wanderRadius;
        Vector3 point = transform.position + new Vector3(circle.x, 0, circle.y);

        NavMeshHit hit;
        if (NavMesh.SamplePosition(point, out hit, _wanderRadius, NavMesh.AllAreas))
        {
            _chooseWanderTarget = false;
            _agent.SetDestination(hit.position);
        }
    }

    void Wander()
    {
        if (IsWithinChaseRange())
        {
            SetState(WrymmState.Chasing);
            CancelInvoke(nameof(ChooseWanderTarget));
        }
        if (!_chooseWanderTarget && !_agent.pathPending && _agent.remainingDistance < 0.3f)
        {
            if (!_agent.hasPath || _agent.velocity.sqrMagnitude == 0f)
            {
                _chooseWanderTarget = true;
                Invoke(nameof(ChooseWanderTarget), Random.Range(4f, 15f));
            }
        }
    }
    override protected void Update()
    {
        switch(_state)
        {
            case WrymmState.Idle:
                Idle();
                break;
            case WrymmState.Wander:
                Wander();
                break;
            case WrymmState.Spawn:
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

        _currentStateTime -= Time.deltaTime;

        base.Update();
    }
}
