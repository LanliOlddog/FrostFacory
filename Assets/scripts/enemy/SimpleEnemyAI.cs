using UnityEngine;

public class SimpleEnemyAI : MonoBehaviour, IDamageable
{
    private enum EnemyState
    {
        Patrol,
        Rush,
        Chase,
        Attack
    }

    [Header("References")]
    [SerializeField] private Transform playerTarget;

    [Header("Patrol")]
    [SerializeField] private float patrolRadius = 4f;
    [SerializeField] private float patrolMoveSpeed = 1.5f;
    [SerializeField] private float patrolPointReachDistance = 0.25f;
    [SerializeField] private float patrolWaitDuration = 1f;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 6f;
    [SerializeField] [Range(10f, 180f)] private float detectionAngle = 110f;
    [SerializeField] private float loseTargetRange = 8f;

    [Header("Combat")]
    [SerializeField] private float rushMoveSpeed = 5.5f;
    [SerializeField] private float rushStopDistance = 1.1f;
    [SerializeField] private float rushStopDuration = 0.35f;
    [SerializeField] private float chaseMoveSpeed = 3.2f;
    [SerializeField] private float attackRange = 1.4f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float attackWindupDistance = 0.35f;
    [SerializeField] private float attackLungeDistance = 0.7f;
    [SerializeField] private float attackWindupDuration = 0.14f;
    [SerializeField] private float attackLungeDuration = 0.16f;

    [Header("Health")]
    [SerializeField] private int maxHealth = 3;

    private EnemyState currentState;
    private Vector3 patrolOrigin;
    private Vector3 currentPatrolPoint;
    private bool hasPatrolPoint;
    private float patrolWaitTimer;
    private float attackTimer;
    private float rushStopTimer;
    private int currentHealth;
    private bool isDead;
    private bool isAttackAnimating;
    private float attackMotionTimer;
    private Vector3 attackMotionDirection;
    private Vector3 attackMotionStartPosition;
    private Vector3 attackWindupTargetPosition;
    private Vector3 attackLungeTargetPosition;

    private void Awake()
    {
        patrolOrigin = transform.position;
        currentHealth = maxHealth;
    }

    private void Start()
    {
        ChangeState(EnemyState.Patrol);
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
        }

        if (isAttackAnimating)
        {
            UpdateAttackMotion();
        }

        switch (currentState)
        {
            case EnemyState.Patrol:
                UpdatePatrolState();
                break;
            case EnemyState.Rush:
                UpdateRushState();
                break;
            case EnemyState.Chase:
                UpdateChaseState();
                break;
            case EnemyState.Attack:
                UpdateAttackState();
                break;
        }
    }

    private void UpdatePatrolState()
    {
        if (CanDetectPlayer())
        {
            Debug.Log($"{name}: Detected player, rushing in.", this);
            ChangeState(EnemyState.Rush);
            return;
        }

        if (!hasPatrolPoint)
        {
            currentPatrolPoint = GetRandomPatrolPoint();
            hasPatrolPoint = true;
            Debug.Log($"{name}: Patrolling toward {currentPatrolPoint}.", this);
        }

        MoveTowards(currentPatrolPoint, patrolMoveSpeed);

        float distanceToPatrolPoint = GetHorizontalDistance(transform.position, currentPatrolPoint);
        if (distanceToPatrolPoint > patrolPointReachDistance)
        {
            return;
        }

        patrolWaitTimer += Time.deltaTime;
        if (patrolWaitTimer >= patrolWaitDuration)
        {
            patrolWaitTimer = 0f;
            hasPatrolPoint = false;
        }
    }

    private void UpdateRushState()
    {
        if (playerTarget == null)
        {
            ChangeState(EnemyState.Patrol);
            return;
        }

        float distanceToPlayer = GetHorizontalDistance(transform.position, playerTarget.position);
        if (distanceToPlayer > loseTargetRange)
        {
            Debug.Log($"{name}: Lost sight of player during rush, returning to patrol.", this);
            ChangeState(EnemyState.Patrol);
            return;
        }

        FaceTarget(playerTarget.position);

        if (distanceToPlayer > rushStopDistance)
        {
            MoveTowards(playerTarget.position, rushMoveSpeed);
            rushStopTimer = 0f;
            return;
        }

        rushStopTimer += Time.deltaTime;
        if (rushStopTimer < rushStopDuration)
        {
            return;
        }

        ChangeState(EnemyState.Attack);
    }

    private void UpdateChaseState()
    {
        if (playerTarget == null)
        {
            ChangeState(EnemyState.Patrol);
            return;
        }

        float distanceToPlayer = GetHorizontalDistance(transform.position, playerTarget.position);
        if (distanceToPlayer > loseTargetRange)
        {
            Debug.Log($"{name}: Lost sight of player, returning to patrol.", this);
            ChangeState(EnemyState.Patrol);
            return;
        }

        if (distanceToPlayer <= attackRange)
        {
            ChangeState(EnemyState.Attack);
            return;
        }

        MoveTowards(playerTarget.position, chaseMoveSpeed);
    }

    private void UpdateAttackState()
    {
        if (playerTarget == null)
        {
            ChangeState(EnemyState.Patrol);
            return;
        }

        float distanceToPlayer = GetHorizontalDistance(transform.position, playerTarget.position);
        if (distanceToPlayer > loseTargetRange)
        {
            Debug.Log($"{name}: Player escaped, returning to patrol.", this);
            ChangeState(EnemyState.Patrol);
            return;
        }

        if (distanceToPlayer > attackRange)
        {
            ChangeState(EnemyState.Rush);
            return;
        }

        FaceTarget(playerTarget.position);

        if (isAttackAnimating || attackTimer > 0f)
        {
            return;
        }

        attackTimer = attackCooldown;
        StartAttackMotion();
    }

    private void ChangeState(EnemyState newState)
    {
        if (currentState == newState)
        {
            return;
        }

        currentState = newState;
        patrolWaitTimer = 0f;
        rushStopTimer = 0f;

        switch (currentState)
        {
            case EnemyState.Patrol:
                hasPatrolPoint = false;
                Debug.Log($"{name}: Enter Patrol state.", this);
                break;
            case EnemyState.Rush:
                Debug.Log($"{name}: Enter Rush state.", this);
                break;
            case EnemyState.Chase:
                Debug.Log($"{name}: Enter Chase state.", this);
                break;
            case EnemyState.Attack:
                Debug.Log($"{name}: Enter Attack state.", this);
                break;
        }
    }

    private bool CanDetectPlayer()
    {
        if (playerTarget == null)
        {
            return false;
        }

        Vector3 directionToPlayer = GetHorizontalDirection(playerTarget.position - transform.position);
        if (directionToPlayer.sqrMagnitude <= 0.0001f)
        {
            return false;
        }

        if (directionToPlayer.magnitude > detectionRange)
        {
            return false;
        }

        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer.normalized);
        return angleToPlayer <= detectionAngle * 0.5f;
    }

    private Vector3 GetRandomPatrolPoint()
    {
        Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
        return patrolOrigin + new Vector3(randomCircle.x, 0f, randomCircle.y);
    }

    private void MoveTowards(Vector3 targetPosition, float moveSpeed)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        FaceTarget(targetPosition);
        Vector3 movement = direction.normalized * moveSpeed * Time.deltaTime;
        if (movement.sqrMagnitude > direction.sqrMagnitude)
        {
            movement = direction;
        }

        transform.position += movement;
    }

    private void FaceTarget(Vector3 targetPosition)
    {
        Vector3 lookDirection = GetHorizontalDirection(targetPosition - transform.position);
        if (lookDirection.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 10f * Time.deltaTime);
    }

    private float GetHorizontalDistance(Vector3 from, Vector3 to)
    {
        return GetHorizontalDirection(to - from).magnitude;
    }

    private Vector3 GetHorizontalDirection(Vector3 direction)
    {
        direction.y = 0f;
        return direction;
    }

    public void ReceiveHit(int damage, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (isDead)
        {
            return;
        }

        currentHealth -= damage;
        Debug.Log($"{name}: Took {damage} damage. Health {Mathf.Max(currentHealth, 0)}/{maxHealth}.", this);

        if (currentHealth > 0)
        {
            return;
        }

        isDead = true;
        Debug.Log($"{name}: Enemy died.", this);
        Destroy(gameObject);
    }

    private void StartAttackMotion()
    {
        if (playerTarget == null)
        {
            return;
        }

        attackMotionDirection = GetHorizontalDirection(playerTarget.position - transform.position).normalized;
        if (attackMotionDirection.sqrMagnitude <= 0.0001f)
        {
            attackMotionDirection = transform.forward;
        }

        attackMotionStartPosition = transform.position;
        attackWindupTargetPosition = attackMotionStartPosition - attackMotionDirection * attackWindupDistance;
        attackLungeTargetPosition = attackMotionStartPosition + attackMotionDirection * attackLungeDistance;
        attackMotionTimer = 0f;
        isAttackAnimating = true;

        Debug.Log($"{name}: Attacking player.", this);
    }

    private void UpdateAttackMotion()
    {
        attackMotionTimer += Time.deltaTime;

        if (attackMotionTimer <= attackWindupDuration)
        {
            float windupT = attackWindupDuration <= 0.001f ? 1f : attackMotionTimer / attackWindupDuration;
            transform.position = Vector3.Lerp(attackMotionStartPosition, attackWindupTargetPosition, windupT);
            return;
        }

        float lungeElapsed = attackMotionTimer - attackWindupDuration;
        if (lungeElapsed <= attackLungeDuration)
        {
            float lungeT = attackLungeDuration <= 0.001f ? 1f : lungeElapsed / attackLungeDuration;
            transform.position = Vector3.Lerp(attackWindupTargetPosition, attackLungeTargetPosition, lungeT);
            return;
        }

        transform.position = attackMotionStartPosition;
        isAttackAnimating = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Application.isPlaying ? patrolOrigin : transform.position, patrolRadius);

        Gizmos.color = Color.cyan;
        Vector3 detectionOrigin = transform.position;
        Gizmos.DrawWireSphere(detectionOrigin, detectionRange);
        Vector3 leftBoundary = Quaternion.AngleAxis(-detectionAngle * 0.5f, Vector3.up) * transform.forward;
        Vector3 rightBoundary = Quaternion.AngleAxis(detectionAngle * 0.5f, Vector3.up) * transform.forward;
        Gizmos.DrawLine(detectionOrigin, detectionOrigin + leftBoundary.normalized * detectionRange);
        Gizmos.DrawLine(detectionOrigin, detectionOrigin + rightBoundary.normalized * detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
