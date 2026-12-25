using UnityEngine;
using UnityEngine.AI;

public enum ZombieState { Idle, Chasing, Attacking }

/// <summary>Lightweight NavMesh zombie: idle, chase, then attack on a cooldown.</summary>
[RequireComponent(typeof(NavMeshAgent), typeof(CapsuleCollider))]
public class ZombieController : MonoBehaviour
{
    [Header("Detection and attack")]
    [SerializeField] private float detectionRadius = 15f;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float attackCooldown = 1.5f;
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.8f;
    [SerializeField] private float destinationRefreshInterval = 0.3f;
    [SerializeField] private float destinationMoveThreshold = 1.25f;
    [SerializeField] private NavMeshAgent agent;

    private Transform player;
    private IDamageReceiver damageReceiver;
    private float destinationTimer;
    private float attackTimer;
    private Vector3 lastDestination;
    private bool warnedAboutNavMesh;
    private bool combatEnabled = true;

    public ZombieState State { get; private set; } = ZombieState.Idle;
    public Transform Target => player;
    public float DetectionRadius => detectionRadius;
    public float AttackRange => attackRange;
    public int AttackDamage => attackDamage;
    public float AttackCooldown => attackCooldown;

    public void Configure(NavMeshAgent navAgent, float speed, float detectRadius, float stopRange, int damage, float cooldown)
    {
        agent = navAgent;
        moveSpeed = speed;
        detectionRadius = detectRadius;
        attackRange = stopRange;
        attackDamage = damage;
        attackCooldown = cooldown;
        if (agent != null) agent.speed = moveSpeed;
    }

    public void SetTarget(Transform target)
    {
        player = target;
        damageReceiver = player != null ? player.GetComponent<IDamageReceiver>() : null;
        if (agent != null) agent.stoppingDistance = attackRange;
    }

    private void Awake()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = attackRange;
    }

    private void Start()
    {
        if (player == null)
        {
            var playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) SetTarget(playerObject.transform);
        }
        SetIdle();
    }

    private void Update()
    {
        if (!combatEnabled)
        {
            SetIdle();
            return;
        }
        if (player == null)
        {
            SetIdle();
            return;
        }

        var distance = Vector3.Distance(transform.position, player.position);
        if (distance > detectionRadius)
        {
            SetIdle();
            return;
        }

        if (distance <= attackRange)
        {
            SetState(ZombieState.Attacking);
            agent.isStopped = true;
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                if (damageReceiver != null) damageReceiver.ReceiveDamage(attackDamage, gameObject);
                else Debug.LogWarning(name + " reached attack range but the player has no IDamageReceiver.");
                attackTimer = attackCooldown;
                AudioManager.Instance?.PlayZombieAttack(transform.position);
            }
            return;
        }

        SetState(ZombieState.Chasing);
        agent.isStopped = false;
        destinationTimer -= Time.deltaTime;
        if (destinationTimer <= 0f || Vector3.Distance(lastDestination, player.position) >= destinationMoveThreshold)
        {
            if (agent.isOnNavMesh) agent.SetDestination(player.position);
            else if (!warnedAboutNavMesh)
            {
                warnedAboutNavMesh = true;
                Debug.LogWarning(name + " is not on a NavMesh; it cannot chase until placed on a baked surface.");
            }
            lastDestination = player.position;
            destinationTimer = destinationRefreshInterval;
        }
    }

    public void SetCombatEnabled(bool enabled)
    {
        combatEnabled = enabled;
        if (!enabled) SetIdle();
    }

    private void SetIdle()
    {
        SetState(ZombieState.Idle);
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    private void SetState(ZombieState nextState)
    {
        if (State == nextState) return;
        State = nextState;
        if (nextState == ZombieState.Attacking) attackTimer = 0f;
        else if (nextState == ZombieState.Chasing) AudioManager.Instance?.PlayZombieGroan(transform.position);
    }
}
