using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class DayManager : MonoBehaviour
{
    [Serializable]
    private sealed class DailyBatch
    {
        public SurvivorData[] profiles = Array.Empty<SurvivorData>();
    }

    [SerializeField] private DailyBatch[] dailyBatches = Array.Empty<DailyBatch>();
    [SerializeField] private SurvivorManager survivors = null;
    [SerializeField] private GameManager game = null;
    [SerializeField] private DayNightController lighting = null;
    [SerializeField] private CampManagementUI terminal = null;
    [SerializeField] private CampManager camp = null;
    [SerializeField] private NarrativeManager narrative = null;

    private bool endingShift;
    private int previousProcessed;
    private int previousCorrect;
    public int CurrentDay { get; private set; }
    public CampTimeOfDay TimeOfDay { get; private set; }
    public bool IsBatchComplete { get; private set; }
    public bool CanEndShift => !endingShift && IsBatchComplete && game.IsActive;
    public bool ShouldRecommendScanner => narrative == null && game.IsActive && IsBatchComplete && CurrentDay == 2 &&
        dailyBatches.Length >= 3 && camp != null && !camp.ScannerUnlocked;
    public int TotalProcessed => previousProcessed + survivors.TotalProcessed;
    public int CorrectDecisions => previousCorrect + survivors.CorrectDecisions;
    public string Objective => !game.IsActive ? string.Empty : ShouldRecommendScanner
        ? "Visit the terminal. A medical scanner is recommended for Day 3." : IsBatchComplete
        ? terminal.IsOpen ? "Manage supplies and research. End your shift when ready." : "Visit the camp management terminal to end your shift."
        : terminal.IsOpen ? "Manage supplies and fund vaccine research." : "Inspect and process today's survivors.";
    public event Action DayChanged;

    private void OnEnable()
    {
        survivors.SurvivorProcessed += OnSurvivorProcessed;
        survivors.BatchCompleted += OnBatchComplete;
    }

    private void OnDisable()
    {
        survivors.SurvivorProcessed -= OnSurvivorProcessed;
        survivors.BatchCompleted -= OnBatchComplete;
    }

    private void Start()
    {
        if (game.IsActive)
            StartDay(1, true);
    }

    private void StartDay(int day, bool immediate)
    {
        CurrentDay = day;
        IsBatchComplete = false;
        TimeOfDay = CampTimeOfDay.Morning;
        lighting.SetTime(TimeOfDay, immediate);
        if (day > dailyBatches.Length || !survivors.StartBatch(dailyBatches[day - 1].profiles))
            Debug.LogError($"Day {day} could not start its survivor batch.", this);

        DayChanged?.Invoke();
    }

    public bool TryEndShift()
    {
        if (!CanEndShift)
            return false;

        endingShift = true;
        IsBatchComplete = false;
        bool continueGame = game.CompleteShift(CurrentDay >= dailyBatches.Length);
        if (continueGame)
        {
            previousProcessed += survivors.TotalProcessed;
            previousCorrect += survivors.CorrectDecisions;
            terminal.Close();
            StartDay(CurrentDay + 1, false);
        }

        endingShift = false;
        DayChanged?.Invoke();
        return true;
    }

    private void OnSurvivorProcessed(SurvivorDecisionResult result)
    {
        if (game.IsActive && survivors.BatchSize > 1 && result.TotalProcessed == survivors.BatchSize - 1)
            ChangeTime(CampTimeOfDay.Evening);
    }

    private void OnBatchComplete(int processed, int correct)
    {
        if (!game.IsActive)
            return;

        IsBatchComplete = true;
        ChangeTime(CampTimeOfDay.Night);
    }

    private void ChangeTime(CampTimeOfDay time)
    {
        TimeOfDay = time;
        lighting.SetTime(time);
        DayChanged?.Invoke();
    }
}
