using System;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public sealed class ZombieAI : MonoBehaviour
{
    public enum Behaviour { Patrol, Chase, Attack, Return }

    [SerializeField] private PlayerHealth player = null;
    [SerializeField] private PlayerInteraction interaction = null;
    [SerializeField] private CampSafeZone safeZone = null;
    [SerializeField] private Transform patrolPoint = null;
    [SerializeField, Min(0f)] private float detectionRange = 10f;
    [SerializeField, Min(0f)] private float patrolSpeed = 1.2f;
    [SerializeField, Min(0f)] private float chaseSpeed = 2.5f;
    [SerializeField, Min(0f)] private float attackRange = 1.5f;
    [SerializeField, Min(1)] private int attackDamage = 15;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.5f;
    [SerializeField, Min(0f)] private float targetLossDelay = 3f;

    private NavMeshAgent agent;
    private NavMeshPath path;
    private Vector3 home;
    private Vector3 lastSeen;
    private float gameplayTime;
    private float lastSeenTime;
    private float nextBite;
    private float nextPath;
    private bool patrolOutbound = true;
    private bool hasPatrolGoal;
    private bool suspended;

    public Behaviour State { get; private set; }
    public bool CanAnimate => player != null && player.GameplayInputEnabled;
    public event Action Attacked;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        path = new NavMeshPath();
    }

    private void Start() => home = transform.position;

    private void OnDisable()
    {
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.isStopped = true;
    }

    private void Update()
    {
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
            return;

        if (player == null || interaction == null || safeZone == null || !player.GameplayInputEnabled)
        {
            if (!suspended)
            {
                suspended = true;
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
            return;
        }

        suspended = false;
        gameplayTime += Time.deltaTime;
        agent.isStopped = false;
        Vector3 offset = player.transform.position - transform.position;
        float distanceSquared = offset.x * offset.x + offset.z * offset.z;
        bool tracking = State == Behaviour.Chase || State == Behaviour.Attack;
        float sightRange = tracking ? detectionRange + 2f : detectionRange;
        bool seesPlayer = !player.IsProtected && distanceSquared <= sightRange * sightRange &&
            interaction.HasClearLineOfSight(transform.position + Vector3.up * 1.38f, transform);

        if (seesPlayer)
        {
            lastSeen = player.transform.position;
            lastSeenTime = gameplayTime;
            if (distanceSquared <= attackRange * attackRange)
            {
                ChangeState(Behaviour.Attack);
                agent.isStopped = true;
                if (offset.x * offset.x + offset.z * offset.z > 0.001f)
                    transform.rotation = Quaternion.LookRotation(new Vector3(offset.x, 0f, offset.z));

                if (gameplayTime >= nextBite)
                {
                    nextBite = gameplayTime + Mathf.Max(0.1f, attackCooldown);
                    if (player.TakeDamage(attackDamage))
                        Attacked?.Invoke();
                }
                return;
            }

            ChangeState(Behaviour.Chase);
        }
        else if (tracking && (player.IsProtected || gameplayTime - lastSeenTime >= targetLossDelay))
        {
            ChangeState(Behaviour.Return);
        }
        else if (tracking)
        {
            ChangeState(Behaviour.Chase);
        }

        switch (State)
        {
            case Behaviour.Chase:
                agent.speed = chaseSpeed;
                if (gameplayTime >= nextPath)
                {
                    nextPath = gameplayTime + 0.2f;
                    if (!SetRoute(lastSeen, 1.3f))
                        agent.ResetPath();
                }
                break;
            case Behaviour.Return:
                agent.speed = patrolSpeed;
                if ((transform.position - home).sqrMagnitude <= 0.42f * 0.42f)
                    ChangeState(Behaviour.Patrol);
                else if (gameplayTime >= nextPath)
                {
                    nextPath = gameplayTime + 0.8f;
                    if (!SetRoute(home, 0.5f))
                        agent.ResetPath();
                }
                break;
            case Behaviour.Patrol:
                agent.speed = patrolSpeed;
                if (patrolPoint == null)
                    break;

                if (hasPatrolGoal && !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 0.35f))
                {
                    patrolOutbound = !patrolOutbound;
                    hasPatrolGoal = false;
                    nextPath = gameplayTime + 1.2f;
                }

                if (!hasPatrolGoal && gameplayTime >= nextPath)
                {
                    hasPatrolGoal = SetRoute(patrolOutbound ? patrolPoint.position : home, 0.7f);
                    nextPath = gameplayTime + 0.8f;
                }
                break;
        }
    }

    private void ChangeState(Behaviour next)
    {
        if (State == next)
            return;

        State = next;
        nextPath = 0f;
        hasPatrolGoal = false;
        agent.ResetPath();
    }

    private bool SetRoute(Vector3 point, float sampleDistance)
    {
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        return NavMesh.SamplePosition(point, out NavMeshHit hit, sampleDistance, filter) &&
            !safeZone.Contains(hit.position) && agent.CalculatePath(hit.position, path) &&
            path.status == NavMeshPathStatus.PathComplete && agent.SetPath(path);
    }
}
