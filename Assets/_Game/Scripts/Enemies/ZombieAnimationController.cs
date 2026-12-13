using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class ZombieAnimationController : MonoBehaviour
{
    private static readonly int Movement = Animator.StringToHash("Movement");
    private static readonly int GaitRate = Animator.StringToHash("Gait Rate");
    private static readonly int Attack = Animator.StringToHash("Attack");

    private Animator animator;
    private ZombieAI zombie;
    private NavMeshAgent agent;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        zombie = GetComponentInParent<ZombieAI>();
        if (zombie != null)
            agent = zombie.GetComponent<NavMeshAgent>();
        animator.applyRootMotion = false;
        animator.speed = 0f;
    }

    private void OnEnable()
    {
        if (zombie != null)
            zombie.Attacked += PlayAttack;
    }

    private void OnDisable()
    {
        if (zombie != null)
            zombie.Attacked -= PlayAttack;
    }

    private void Update()
    {
        bool canMove = zombie != null && zombie.CanAnimate && agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
        animator.speed = canMove ? 1f : 0f;
        if (!canMove)
            return;

        float speed = agent.velocity.magnitude;
        bool chasing = zombie.State == ZombieAI.Behaviour.Chase;
        animator.SetFloat(Movement, speed > 0.06f ? (chasing ? 2f : 1f) : 0f, 0.10f, Time.deltaTime);
        float authoredSpeed = chasing ? 2.5f : 1.2f;
        animator.SetFloat(GaitRate, Mathf.Clamp(speed / authoredSpeed, 0.72f, 1.3f));
    }

    private void PlayAttack() => animator.SetTrigger(Attack);
}
