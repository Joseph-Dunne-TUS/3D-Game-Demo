using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum SurvivorDecision { Admit, Reject }

public readonly struct SurvivorDecisionResult
{
    public SurvivorData Profile { get; }
    public SurvivorDecision Decision { get; }
    public bool IsCorrect { get; }
    public int TotalProcessed { get; }
    public int CorrectDecisions { get; }

    internal SurvivorDecisionResult(SurvivorData profile, SurvivorDecision decision, bool isCorrect,
        int totalProcessed, int correctDecisions)
    {
        Profile = profile;
        Decision = decision;
        IsCorrect = isCorrect;
        TotalProcessed = totalProcessed;
        CorrectDecisions = correctDecisions;
    }
}

[DisallowMultipleComponent]
public sealed class SurvivorManager : MonoBehaviour
{
    [SerializeField] private SurvivorNPC survivorPrefab = null;
    [SerializeField] private SurvivorData[] startingProfiles = Array.Empty<SurvivorData>();
    [SerializeField] private bool startBatchAutomatically = true;
    [SerializeField] private Transform npcRoot = null;
    [SerializeField] private Transform survivorSpawnPoint = null;
    [SerializeField] private Transform inspectionPoint = null;
    [SerializeField] private PlayerInteraction player = null;
    [SerializeField] private SurvivorInspectionUI inspectionUI = null;
    [SerializeField] private InputActionReference admit = null;
    [SerializeField] private InputActionReference reject = null;
    [SerializeField, Min(0f)] private float processingDistance = 3f;
    [SerializeField, Min(0f)] private float nextSurvivorDelay = 1.5f;
    [SerializeField, Min(0f)] private float feedbackDuration = 3f;

    private SurvivorData[] batch = Array.Empty<SurvivorData>();
    private InputAction admitAction;
    private InputAction rejectAction;
    private bool batchRunning;
    private bool processingEnded;
    private float nextArrival;

    public SurvivorNPC ActiveSurvivor { get; private set; }
    public SurvivorNPC InspectableSurvivor { get; private set; }
    public Transform SurvivorSpawnPoint => survivorSpawnPoint;
    public int TotalProcessed { get; private set; }
    public int CorrectDecisions { get; private set; }
    public int BatchSize => batch.Length;
    public bool BatchRunning => batchRunning;

    public event Action<SurvivorDecisionResult> SurvivorProcessed;
    public event Action<int, int> BatchCompleted;

    private void OnEnable()
    {
        admitAction = EnableAction(admit);
        rejectAction = EnableAction(reject);
    }

    private void Start()
    {
        if (startBatchAutomatically && !batchRunning && !StartConfiguredBatch())
            Debug.LogWarning("Survivor Manager could not start its configured batch. Check profiles, scene references and actions.", this);
    }

    private void OnDisable()
    {
        DisposeAction(ref admitAction);
        DisposeAction(ref rejectAction);
        if (inspectionUI != null)
            inspectionUI.SetInspectionVisible(false);
    }

    private void OnDestroy() => RemoveActiveSurvivor();

    public bool StartConfiguredBatch() => StartBatch(startingProfiles);

    public bool StartBatch(IReadOnlyList<SurvivorData> profiles)
    {
        if (processingEnded || batchRunning || profiles == null || profiles.Count == 0 || !IsConfigured())
            return false;

        SurvivorData[] nextBatch = new SurvivorData[profiles.Count];
        for (int i = 0; i < nextBatch.Length; i++)
        {
            if (profiles[i] == null)
                return false;

            nextBatch[i] = profiles[i];
        }

        batch = nextBatch;
        TotalProcessed = 0;
        CorrectDecisions = 0;
        batchRunning = true;
        inspectionUI.ResetBatch();
        SpawnSurvivor();
        return true;
    }

    private bool IsConfigured() => isActiveAndEnabled && survivorPrefab != null && npcRoot != null &&
        inspectionPoint != null && player != null && inspectionUI != null && admitAction != null && rejectAction != null;

    public void StopProcessing()
    {
        processingEnded = true;
        batchRunning = false;
        RemoveActiveSurvivor();
        inspectionUI.ResetBatch();
    }

    private void LateUpdate()
    {
        if (!batchRunning)
            return;

        if (ActiveSurvivor == null)
        {
            if (Time.time >= nextArrival)
                SpawnSurvivor();

            return;
        }

        bool canReach = CanReach(ActiveSurvivor);
        InspectableSurvivor = canReach ? ActiveSurvivor : null;
        inspectionUI.SetInspectionVisible(canReach && player.InteractionEnabled);
        if (!canReach || !player.GameplayInputEnabled)
            return;

        bool admitPressed = admitAction.WasPressedThisFrame();
        bool rejectPressed = rejectAction.WasPressedThisFrame();
        if (admitPressed == rejectPressed)
            return;

        ProcessSurvivor(admitPressed ? SurvivorDecision.Admit : SurvivorDecision.Reject);
    }

    private bool CanReach(SurvivorNPC survivor) => survivor.IsAvailable &&
        (player.ViewOrigin - survivor.ProcessingPosition).sqrMagnitude <= processingDistance * processingDistance &&
        player.HasClearLineOfSight(survivor.ProcessingPosition, survivor.transform);

    private void SpawnSurvivor()
    {
        ActiveSurvivor = Instantiate(survivorPrefab, inspectionPoint.position, inspectionPoint.rotation, npcRoot);
        ActiveSurvivor.name = survivorPrefab.name;
        ActiveSurvivor.Initialize(batch[TotalProcessed]);
        ActiveSurvivor.ExaminationChanged += RefreshFindings;
        inspectionUI.ShowSurvivor(ActiveSurvivor, TotalProcessed + 1, BatchSize);
    }

    private void ProcessSurvivor(SurvivorDecision decision)
    {
        SurvivorNPC survivor = ActiveSurvivor;
        InspectableSurvivor = null;
        if (!survivor.TryMarkProcessed())
            return;

        SurvivorData profile = survivor.Profile;
        bool isCorrect = (decision == SurvivorDecision.Reject) == profile.IsInfected;
        TotalProcessed++;
        if (isCorrect)
            CorrectDecisions++;

        SurvivorDecisionResult result = new SurvivorDecisionResult(profile, decision, isCorrect, TotalProcessed, CorrectDecisions);
        RemoveActiveSurvivor();
        inspectionUI.SetInspectionVisible(false);
        inspectionUI.ShowDecision(result, feedbackDuration);
        bool completed = TotalProcessed >= BatchSize;
        if (completed)
        {
            batchRunning = false;
            inspectionUI.ShowBatchComplete(result.TotalProcessed, result.CorrectDecisions);
        }
        else
        {
            nextArrival = Time.time + nextSurvivorDelay;
        }

        SurvivorProcessed?.Invoke(result);
        if (completed && !processingEnded)
            BatchCompleted?.Invoke(result.TotalProcessed, result.CorrectDecisions);
    }

    private void RefreshFindings() => inspectionUI.RefreshFindings(ActiveSurvivor);

    private void RemoveActiveSurvivor()
    {
        SurvivorNPC survivor = ActiveSurvivor;
        ActiveSurvivor = null;
        if (survivor == null)
            return;

        survivor.ExaminationChanged -= RefreshFindings;
        survivor.gameObject.SetActive(false);
        Destroy(survivor.gameObject);
    }

    private static InputAction EnableAction(InputActionReference reference)
    {
        InputAction action = reference != null ? reference.action?.Clone() : null;
        action?.Enable();
        return action;
    }

    private static void DisposeAction(ref InputAction action)
    {
        action?.Disable();
        action?.Dispose();
        action = null;
    }
}
