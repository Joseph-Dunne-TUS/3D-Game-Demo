using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class ZombieAudio : MonoBehaviour
{
    [SerializeField] private CampaignAudio campaign;
    [SerializeField] private AudioLibrary library;
    [SerializeField] private Vector2 groanInterval = new Vector2(11f, 21f);
    [SerializeField] private Vector2 pitchRange = new Vector2(0.91f, 1.08f);
    [SerializeField, Range(0f, 1f)] private float groanVolume = 0.88f;
    [SerializeField, Range(0f, 1f)] private float attackVolume = 0.56f;
    [SerializeField] private Vector2 attackSegment = new Vector2(0.27f, 1.07f);
    [SerializeField] private Vector2[] groanSegments =
    {
        new Vector2(0.65f, 2.7f), new Vector2(5.5f, 2.8f), new Vector2(9.9f, 2.4f)
    };

    private ZombieAI zombie;
    private AudioSource output;
    private float nextGroan;
    private bool wasChasing;

    private void Awake()
    {
        zombie = GetComponentInParent<ZombieAI>();
        output = GetComponent<AudioSource>();
        nextGroan = Random.Range(2.5f, 7f);
    }

    private void OnEnable()
    {
        if (zombie != null) zombie.Attacked += Attack;
    }

    private void OnDisable()
    {
        if (zombie != null) zombie.Attacked -= Attack;
        if (output != null) output.Stop();
    }

    private void Update()
    {
        if (campaign == null || !campaign.WorldAudioEnabled)
        {
            if (output.isPlaying) output.Stop();
            return;
        }

        if (zombie == null || library == null) return;
        nextGroan -= Time.deltaTime;
        bool chasing = zombie.State == ZombieAI.Behaviour.Chase;
        if ((chasing && !wasChasing && nextGroan < 4f || nextGroan <= 0f) &&
            !output.isPlaying && zombie.State != ZombieAI.Behaviour.Attack)
        {
            AudioClip cue = chasing && !wasChasing && library.zombieDetection != null
                ? library.zombieDetection : library.zombieGroan;
            Vector2 segment = cue == library.zombieGroan && groanSegments.Length > 0
                ? groanSegments[Random.Range(0, groanSegments.Length)] : default;
            AudioSlice.Play(output, cue, segment, groanVolume, Random.Range(pitchRange.x, pitchRange.y));
            nextGroan = Random.Range(groanInterval.x, groanInterval.y);
        }
        wasChasing = chasing || zombie.State == ZombieAI.Behaviour.Attack;
    }

    private void Attack()
    {
        if (library != null && campaign != null && campaign.WorldAudioEnabled)
            AudioSlice.Play(output, library.zombieAttack, attackSegment, attackVolume, Random.Range(pitchRange.x, pitchRange.y));
    }
}
