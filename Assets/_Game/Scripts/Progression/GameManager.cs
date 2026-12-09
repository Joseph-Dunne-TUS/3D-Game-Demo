using System;
using UnityEngine;

public enum CampGameState { Active, Victory, Defeat }

[DisallowMultipleComponent]
public sealed class GameManager : MonoBehaviour
{
    [SerializeField] private CampManager camp = null;
    [SerializeField] private DayManager days = null;
    [SerializeField] private SurvivorManager survivors = null;
    [SerializeField] private PlayerController player = null;
    [SerializeField] private PlayerInteraction interaction = null;
    [SerializeField] private PlayerHealth playerHealth = null;
    [SerializeField] private CampManagementUI terminal = null;
    [SerializeField] private GameResultUI results = null;

    private bool settlingShift;
    public CampGameState State { get; private set; }
    public int DaysCompleted { get; private set; }
    public bool IsActive => State == CampGameState.Active;
    public event Action StateChanged;

    private void OnEnable()
    {
        camp.ResourcesChanged += CheckStability;
        if (playerHealth != null) playerHealth.Died += OnPlayerDeath;
    }

    private void OnDisable()
    {
        camp.ResourcesChanged -= CheckStability;
        if (playerHealth != null) playerHealth.Died -= OnPlayerDeath;
    }
    private void Start() => CheckStability();

    internal bool CompleteShift(bool finalDay)
    {
        if (!IsActive || settlingShift)
            return false;

        settlingShift = true;
        camp.FeedResidents();
        DaysCompleted++;
        settlingShift = false;
        if (camp.Stability == 0)
            EndGame(CampGameState.Defeat, "Camp stability collapsed.");
        else if (finalDay && camp.Research >= 100)
            EndGame(CampGameState.Victory, "The camp completed its vaccine research.");
        else if (finalDay)
            EndGame(CampGameState.Defeat, "The final shift ended before the vaccine was ready.");

        return IsActive;
    }

    private void CheckStability()
    {
        if (IsActive && !settlingShift && camp.Stability == 0)
            EndGame(CampGameState.Defeat, camp.LastDecisionCausedOutbreak ? "An infection outbreak caused the camp to collapse." : "Camp stability collapsed.");
    }

    private void OnPlayerDeath()
    {
        if (IsActive)
            EndGame(CampGameState.Defeat, "You were overwhelmed by the infected.");
    }

    private void EndGame(CampGameState state, string reason)
    {
        State = state;
        camp.Close();
        terminal.Close();
        survivors.StopProcessing();
        player.SetMovementInputEnabled(false);
        player.SetCameraInputEnabled(false);
        player.SetCursorCaptured(false);
        interaction.SetInteractionEnabled(false);
        results.Show(state, reason, DaysCompleted, days.TotalProcessed, days.CorrectDecisions, camp);
        StateChanged?.Invoke();
    }
}
