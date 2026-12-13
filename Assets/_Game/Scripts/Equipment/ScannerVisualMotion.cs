using UnityEngine;

[DisallowMultipleComponent]
public sealed class ScannerVisualMotion : MonoBehaviour
{
    [SerializeField] private Transform motionPivot = null;
    [SerializeField] private Vector3 loweredOffset = new Vector3(0.055f, -0.36f, -0.035f);
    [SerializeField, Min(0.01f)] private float transitionSeconds = 0.18f;

    private GameObject visualRoot;
    private CharacterController player;
    private bool presented;
    private float raised;
    private float phase;
    private float stride;
    private float sprint;
    private float scanPulse;
    private Vector3 restPosition;
    private Quaternion restRotation;

    private void Awake()
    {
        player = GetComponentInParent<CharacterController>();
        if (motionPivot != null)
        {
            restPosition = motionPivot.localPosition;
            restRotation = motionPivot.localRotation;
        }
    }

    internal void Present(GameObject visuals, bool show, bool easeOut)
    {
        visualRoot = visuals;
        presented = show;
        if (show)
        {
            ApplyPose();
            if (visualRoot != null)
                visualRoot.SetActive(true);
            return;
        }

        if (!easeOut)
        {
            raised = phase = stride = sprint = scanPulse = 0f;
            if (visualRoot != null)
                visualRoot.SetActive(false);
        }
    }

    internal void PlayScan() => scanPulse = 1f;

    private void LateUpdate()
    {
        if (motionPivot == null || visualRoot == null || !visualRoot.activeSelf)
            return;

        float delta = Time.deltaTime;
        raised = Mathf.MoveTowards(raised, presented ? 1f : 0f, delta / transitionSeconds);
        if (!presented && raised <= 0f)
        {
            visualRoot.SetActive(false);
            return;
        }

        Vector3 velocity = player != null ? player.velocity : Vector3.zero;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        float response = 1f - Mathf.Exp(-11f * delta);
        stride = Mathf.Lerp(stride, Mathf.InverseLerp(0.15f, 4f, speed), response);
        sprint = Mathf.Lerp(sprint, Mathf.InverseLerp(4.2f, 6.3f, speed), response);
        phase = Mathf.Repeat(phase + delta * Mathf.Lerp(1.7f, 12f, stride), Mathf.PI * 4f);
        scanPulse = Mathf.MoveTowards(scanPulse, 0f, delta * 4f);
        ApplyPose();
    }

    private void ApplyPose()
    {
        if (motionPivot == null)
            return;

        float ease = Mathf.SmoothStep(0f, 1f, raised);
        float side = Mathf.Sin(phase * 0.5f) * stride;
        float bob = Mathf.Sin(phase) * Mathf.Lerp(0.003f, 0.012f, stride);
        float tap = Mathf.Sin(scanPulse * Mathf.PI);
        motionPivot.localPosition = restPosition + (1f - ease) * loweredOffset +
            new Vector3(side * 0.012f, bob - sprint * 0.065f + tap * 0.013f, tap * 0.035f);
        motionPivot.localRotation = restRotation * Quaternion.Euler(
            (1f - ease) * 20f + sprint * 10f - tap * 6f, side * 1.4f, side * 2.5f);
    }
}
