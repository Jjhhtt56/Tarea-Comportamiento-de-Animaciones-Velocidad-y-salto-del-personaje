using System.Collections;
using UnityEngine;

public class SmartEnemy : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Chase,
        Return
    }

    [Header("Referencias")]
    public Animator animator;
    public Transform targetCharacter;

    [Header("Ruta de patrulla (4 puntos)")]
    public Transform[] patrolPoints = new Transform[4];
    public float waitTimeAtPoint = 1.5f;
    public float patrolSpeed = 3.5f;

    [Header("Seguimiento")]
    public float chaseSpeed = 5.5f;
    public float minDistance = 2f;

    [Header("Detección visual (Producto punto)")]
    [Range(1f, 360f)] public float fieldOfViewAngle = 90f;
    public float detectionRange = 12f;
    public float rotationSpeed = 10f;

    [Header("Abandono y retorno")]
    public float maxChaseDistanceFromArea = 10f;
    public float returnSpeed = 4.5f;

    [Header("Estado (solo lectura / depuración)")]
    [SerializeField] private EnemyState currentState = EnemyState.Patrol;

    private int currentPointIndex = 0;
    private Vector3 target;
    private Vector3 returnTarget;
    private bool isWaiting = false;
    private bool isActuallyMoving = false;
    private Coroutine waitCoroutine;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void Start()
    {
        if (HasValidPatrolPoints())
        {
            currentPointIndex = 0;
            target = patrolPoints[0].position;
        }
        else
        {
            target = transform.position;
        }

        currentState = EnemyState.Patrol;
    }

    private void Update()
    {
        isActuallyMoving = false;

        switch (currentState)
        {
            case EnemyState.Patrol:
                PingPong();

                if (Looking())
                {
                    CancelWaiting();
                    currentState = EnemyState.Chase;
                }
                break;

            case EnemyState.Chase:
                Follower();

                if (ShouldAbandonChase())
                {
                    StartReturnToPatrol();
                }
                break;

            case EnemyState.Return:
                ReturnToPatrol();
                break;
        }

        UpdateAnimations();
    }

    private void PingPong()
    {
        if (!HasValidPatrolPoints() || isWaiting) return;

        target = patrolPoints[currentPointIndex].position;
        isActuallyMoving = MoveAndRotateTowards(target, patrolSpeed);

        Vector3 goals = target - transform.position;
        if (goals.sqrMagnitude < 0.001f)
        {
            transform.position = target;
            isActuallyMoving = false;
            waitCoroutine = StartCoroutine(WaitAndAdvancePoint());
        }
    }

    private IEnumerator WaitAndAdvancePoint()
    {
        isWaiting = true;
        isActuallyMoving = false;

        if (waitTimeAtPoint > 0f)
        {
            yield return new WaitForSeconds(waitTimeAtPoint);
        }

        currentPointIndex = (currentPointIndex + 1) % patrolPoints.Length;
        target = patrolPoints[currentPointIndex].position;
        isWaiting = false;
        waitCoroutine = null;
    }

    private void CancelWaiting()
    {
        if (waitCoroutine != null)
        {
            StopCoroutine(waitCoroutine);
            waitCoroutine = null;
        }
        isWaiting = false;
    }

    private void Follower()
    {
        if (targetCharacter == null) return;

        Vector3 direction = targetCharacter.position - transform.position;
        Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z);

        if (flatDirection.sqrMagnitude > 0.0001f)
        {
            RotateTowardsDirection(flatDirection);
        }

        if (direction.sqrMagnitude > minDistance * minDistance)
        {
            Vector3 nextPos = Vector3.MoveTowards(
                transform.position,
                targetCharacter.position,
                chaseSpeed * Time.deltaTime
            );

            isActuallyMoving = (nextPos - transform.position).sqrMagnitude > 0.00001f;
            transform.position = nextPos;
        }
        else
        {
            // Dentro de la distancia mínima: se queda quieto -> Idle
            isActuallyMoving = false;
        }
    }

    private bool Looking()
    {
        if (targetCharacter == null) return false;

        Vector3 toTarget = targetCharacter.position - transform.position;
        float sqrDist = toTarget.sqrMagnitude;

        if (sqrDist <= 0.0001f) return true;
        if (sqrDist > detectionRange * detectionRange) return false;

        Vector3 dirToTarget = toTarget.normalized;
        float dot = Vector3.Dot(transform.forward, dirToTarget);
        float threshold = Mathf.Cos((fieldOfViewAngle * 0.5f) * Mathf.Deg2Rad);

        return dot >= threshold;
    }

    private bool ShouldAbandonChase()
    {
        if (targetCharacter == null) return true;
        if (!HasValidPatrolPoints()) return false;

        return DistanceToPatrolArea(transform.position) > maxChaseDistanceFromArea;
    }

    private void StartReturnToPatrol()
    {
        CancelWaiting();

        if (HasValidPatrolPoints())
        {
            int nearestIndex = GetNearestPatrolPointIndex(transform.position);
            currentPointIndex = nearestIndex;
            returnTarget = patrolPoints[nearestIndex].position;
        }
        else
        {
            returnTarget = transform.position;
        }

        currentState = EnemyState.Return;
    }

    private void ReturnToPatrol()
    {
        isActuallyMoving = MoveAndRotateTowards(returnTarget, returnSpeed);

        Vector3 toReturn = returnTarget - transform.position;
        if (toReturn.sqrMagnitude < 0.001f)
        {
            transform.position = returnTarget;
            target = returnTarget;
            isActuallyMoving = false;
            currentState = EnemyState.Patrol;
        }
    }

    private void UpdateAnimations()
    {
        if (animator == null) return;

        bool isRunning = currentState == EnemyState.Chase && isActuallyMoving;
        bool isWalking = !isRunning && isActuallyMoving &&
                         (currentState == EnemyState.Patrol || currentState == EnemyState.Return);

        animator.SetBool("isRunning", isRunning);
        animator.SetBool("isWalking", isWalking);
    }

    private bool MoveAndRotateTowards(Vector3 destination, float moveSpeed)
    {
        Vector3 toDest = destination - transform.position;
        Vector3 flatDir = new Vector3(toDest.x, 0f, toDest.z);

        if (flatDir.sqrMagnitude > 0.0001f)
        {
            RotateTowardsDirection(flatDir);
        }

        Vector3 nextPos = Vector3.MoveTowards(transform.position, destination, moveSpeed * Time.deltaTime);
        bool moved = (nextPos - transform.position).sqrMagnitude > 0.00001f;
        transform.position = nextPos;
        return moved;
    }

    private void RotateTowardsDirection(Vector3 direction)
    {
        Quaternion targetRot = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRot,
            rotationSpeed * Time.deltaTime
        );
    }

    private bool HasValidPatrolPoints()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return false;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            if (patrolPoints[i] == null) return false;
        }
        return true;
    }

    private int GetNearestPatrolPointIndex(Vector3 origin)
    {
        int bestIndex = 0;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            float sqr = (patrolPoints[i].position - origin).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    private float DistanceToPatrolArea(Vector3 point)
    {
        float minSqr = float.MaxValue;

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            Vector3 a = patrolPoints[i].position;
            Vector3 b = patrolPoints[(i + 1) % patrolPoints.Length].position;

            Vector3 closest = ClosestPointOnSegment(point, a, b);
            float sqr = (point - closest).sqrMagnitude;
            if (sqr < minSqr) minSqr = sqr;
        }

        return Mathf.Sqrt(minSqr);
    }

    private static Vector3 ClosestPointOnSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float abSqr = ab.sqrMagnitude;
        if (abSqr <= 0.00001f) return a;

        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / abSqr);
        return a + ab * t;
    }

    private void OnDrawGizmosSelected()
    {
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] == null) continue;
                Gizmos.DrawSphere(patrolPoints[i].position, 0.25f);

                Transform next = patrolPoints[(i + 1) % patrolPoints.Length];
                if (next != null)
                    Gizmos.DrawLine(patrolPoints[i].position, next.position);
            }
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        float halfAngle = fieldOfViewAngle * 0.5f;
        Vector3 leftDir = Quaternion.Euler(0f, -halfAngle, 0f) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0f, halfAngle, 0f) * transform.forward;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, leftDir * detectionRange);
        Gizmos.DrawRay(transform.position, rightDir * detectionRange);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, minDistance);
    }
}