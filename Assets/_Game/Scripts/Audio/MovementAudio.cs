using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class MovementAudio : MonoBehaviour
{
    [SerializeField] private CampaignAudio campaign;
    [SerializeField] private AudioLibrary library;
    [SerializeField, Min(0.1f)] private float walkStride = 1.8f;
    [SerializeField, Min(0.1f)] private float fastStride = 2.0f;
    [SerializeField, Min(0.2f)] private float fastSpeed = 5.2f;
    [SerializeField, Range(0f, 1f)] private float stepVolume = 0.44f;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);
    [SerializeField] private Vector2[] steps =
    {
        new Vector2(0.035f, 0.215f), new Vector2(0.59f, 0.285f),
        new Vector2(1.13f, 0.27f), new Vector2(1.67f, 0.27f)
    };

    private AudioSource output;
    private CharacterController player;
    private NavMeshAgent agent;
    private float travelled;
    private bool takingSteps;
    private int previousStep = -1;

    private void Awake()
    {
        output = GetComponent<AudioSource>();
        player = GetComponentInParent<CharacterController>();
        agent = GetComponentInParent<NavMeshAgent>();
    }

    private void OnDisable()
    {
        if (output != null)
            output.Stop();
        takingSteps = false;
    }

    private void LateUpdate()
    {
        Vector3 velocity = player != null && player.enabled && player.isGrounded ? player.velocity :
            agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.isStopped ? agent.velocity : Vector3.zero;
        velocity.y = 0f;
        float speed = velocity.magnitude;
        if (campaign == null || !campaign.WorldAudioEnabled || speed < 0.15f)
        {
            if (takingSteps)
                ResetSteps();
            return;
        }

        if (library == null || library.footsteps == null || steps == null || steps.Length == 0)
            return;

        float stride = speed >= fastSpeed ? fastStride : walkStride;
        if (!takingSteps)
        {
            takingSteps = true;
            travelled = stride * 0.58f;
        }

        travelled += speed * Time.deltaTime;
        if (travelled < stride)
            return;

        travelled %= stride;
        int next = Random.Range(0, steps.Length);
        if (next == previousStep && steps.Length > 1)
            next = (next + 1) % steps.Length;
        previousStep = next;
        float pitch = Random.Range(pitchRange.x, pitchRange.y) * (speed >= fastSpeed ? 1.08f : 1f);
        AudioSlice.Play(output, library.footsteps, steps[next], stepVolume * Random.Range(0.88f, 1f), pitch);
    }

    internal void ResetSteps()
    {
        takingSteps = false;
        travelled = 0f;
        output.Stop();
    }
}
