using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using static UnityEditor.Timeline.TimelinePlaybackControls;
public class EnemyStateMachine : StateManager<EnemyStateMachine.EEnemyState>
{
    public enum EEnemyState
    {
        Patrol,
        Idle,
        Chase,
        Attack,
        Die,
    }

    public enum EnemyType
    {
        Scab,
        CarnPlant,
        MushroomSpider
    }

    private EnemyStateContext _context;
    
    private float currentHP;
    private float _invulnDuration = 0.2f;
    private float _lastTimeHit;
    public bool isDead {  get; private set; }

    [Header("Stats")]
    [SerializeField] private float maxHP;
    [SerializeField] private EnemyType _enemyType;
    public string enemyID;

    [Header("Components")]
    [SerializeField] private Material _enemyRenderer;
    [SerializeField] private LayerMask _whatIsGround, _whatIsPlayer; //layers for ground and player

    [Header("Patrol State")]
    [SerializeField] private float _walkPointRange;
    [SerializeField] private float _maxPatrolRadius;
    [SerializeField] private float _homeRadius;

    [Header("Attack State")]
    [SerializeField] private float _sightRange;
    [SerializeField] private float _attackRange;
    [SerializeField] private Collider _attackHitbox;

    [Header("Carn Plant Settings")]
    public bool startInSleep = false;
    public string cutsceneID = null;

    [Header("Cutscene Settings")]
    public bool doNotPauseInCutscene = false;
    private bool _isRotatingEnabled = true;
    private Vector3 _patrolStartingPosition;
    private bool _patrolStartingPositionSet;
    private Color _originalColor;
    private Transform _player; //player position reference
    private Transform _selfTransform;
    private EnemyStateMachine _enemyStateMachine;//context reference
    private Animator _animator;
    private NavMeshAgent _agent; //navmesh agent reference
    private ParticleSystem _particleEmitter;

     private void Awake()
    {
        if (_enemyType == EnemyType.Scab)
            _particleEmitter = GetComponent<ParticleSystem>();
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();
        _selfTransform = transform;
        _enemyStateMachine = this;
        _player = FirstPersonController.instance.transform;
        _originalColor = _enemyRenderer.color;
        currentHP = maxHP; //make sure enemy starts with max HP

        _context = new EnemyStateContext(_enemyType, _enemyRenderer, _originalColor, _agent, _player, _whatIsGround, _attackHitbox, _whatIsPlayer, _animator, _particleEmitter, _sightRange,
            _attackRange, _walkPointRange, _selfTransform, _isRotatingEnabled, _enemyStateMachine, _patrolStartingPosition, _patrolStartingPositionSet, _maxPatrolRadius, _homeRadius);
        InitializeStates();
    }

    private void Start()
    {
        if (EnemyManager.instance.killedEnemyList.Contains(enemyID))
        {
            GameObject.Destroy(gameObject);
        }
    }

    public void TakeDamage(float amount)
    { 

        if (isDead) return;

        if (Time.time < _lastTimeHit + _invulnDuration) //apply invulnerability for 0.2s to prevent multiple instances of damage
            return;

        currentHP -= amount;
        _lastTimeHit = Time.time;

        if (_enemyRenderer != null)
            StartCoroutine(FlashRed());
        if (_enemyType == EnemyType.Scab || _enemyType == EnemyType.MushroomSpider)
            TransitionToState(EEnemyState.Chase);

        if (currentHP <= 0)
        {
            isDead = true;
            TransitionToState(EEnemyState.Die);
        }
    }

   


    private void InitializeStates()
    {
        States.Add(EEnemyState.Idle, new EnemyStateIdle(_context, EEnemyState.Idle));
        States.Add(EEnemyState.Patrol, new EnemyStatePatrol(_context, EEnemyState.Patrol));
        States.Add(EEnemyState.Chase, new EnemyStateChase(_context, EEnemyState.Chase));
        States.Add(EEnemyState.Attack, new EnemyStateAttack(_context, EEnemyState.Attack));
        States.Add(EEnemyState.Die, new EnemyStateDie(_context, EEnemyState.Die));
        CurrentState = States[EEnemyState.Idle];
        TransitionToState(EEnemyState.Idle);
    }

    IEnumerator FlashRed() //coroutine to set red flash as indicator for damage for 0.1s
    {
        _enemyRenderer.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        _enemyRenderer.color = _originalColor;
    }

    public void EnableAttackHitbox()//ANIM EVENT
    {
        _attackHitbox.enabled = true;
    }

    public void DisableAttackHitbox()//ANIM EVENT
    {
        _attackHitbox.enabled = false;
    }

    public void DisableRotation() //ANIM EVENT used for stopping rotation of carn plant when attacking
    {
        _context.IsRotatingEnabled = false;
    }

    public void EnableRotation()//ANIM EVENT
    {
        _context.IsRotatingEnabled = true;
    }

    private void DestroyEnemy() //ANIM EVENT
    {
        GameObject.Destroy(gameObject);
    }

    public Coroutine StartStateCoroutine(IEnumerator routine) //allows coroutines in other non-monobehaviour states
    {
        return StartCoroutine(routine);
    }

    public void StopStateCoroutine(IEnumerator routine) //allows coroutines in other non-monobehaviour states
    {
        StopCoroutine(routine);
    }
}
