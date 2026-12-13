using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(120)]
public sealed class NarrativeManager : MonoBehaviour
{
    [SerializeField] private NarrativeContent content = null;
    [SerializeField] private DayManager days = null;
    [SerializeField] private SurvivorManager survivors = null;
    [SerializeField] private CampManager camp = null;
    [SerializeField] private GameManager game = null;
    [SerializeField] private PlayerController player = null;
    [SerializeField] private PlayerInteraction interaction = null;
    [SerializeField] private CampManagementUI terminal = null;
    [SerializeField] private SupplyCrate[] crates = Array.Empty<SupplyCrate>();
    [SerializeField] private GameObject interactionHud = null;
    [SerializeField] private GameObject briefing = null;
    [SerializeField] private SurvivorDialogueUI survivorDialogue = null;
    [SerializeField] private GameObject radio = null;
    [SerializeField] private TMP_Text sender = null;
    [SerializeField] private TMP_Text subject = null;
    [SerializeField] private TMP_Text message = null;
    [SerializeField] private AudioSource radioAudio = null;
    [SerializeField] private AudioClip radioCue = null;
    [SerializeField] private AudioClip radioTexture = null;

    private readonly GameplayInputPause inputPause = new GameplayInputPause();
    private readonly Queue<(string Title, string Body, bool DayTwoCompletion)> transmissions = new();
    private SurvivorNPC displayedSurvivor;
    private int announcedDay;
    private int announcedCompletion;
    private bool announcedResearch;
    private bool showingScannerRecommendation;
    private float radioRemaining;

    public bool IsBriefingOpen => briefing != null && briefing.activeSelf;
    public int HealthyAdmitted { get; private set; }
    public int HealthyRejected { get; private set; }
    public int InfectedAdmitted { get; private set; }
    public int InfectedRejected { get; private set; }
    public int SuppliesCollected { get; private set; }
    public int IncorrectDecisions => days.TotalProcessed - days.CorrectDecisions;

    private void OnEnable()
    {
        days.DayChanged += OnDayChanged;
        survivors.SurvivorProcessed += OnSurvivorProcessed;
        camp.ResourcesChanged += OnResourcesChanged;
        game.StateChanged += OnGameStateChanged;
        foreach (SupplyCrate crate in crates)
            if (crate != null) crate.Collected += OnSuppliesCollected;
    }

    private void OnDisable()
    {
        if (days != null) days.DayChanged -= OnDayChanged;
        if (survivors != null) survivors.SurvivorProcessed -= OnSurvivorProcessed;
        if (camp != null) camp.ResourcesChanged -= OnResourcesChanged;
        if (game != null) game.StateChanged -= OnGameStateChanged;
        foreach (SupplyCrate crate in crates)
            if (crate != null) crate.Collected -= OnSuppliesCollected;

        if (game != null && game.IsActive && IsBriefingOpen && player != null && player.isActiveAndEnabled &&
            interaction != null && interaction.isActiveAndEnabled && interactionHud != null)
            BeginShift();
        if (radio != null) radio.SetActive(false);
        if (survivorDialogue != null) survivorDialogue.Present(null);
    }

    private void Start()
    {
        if (!game.IsActive)
            return;

        inputPause.Suspend(player, interaction, interactionHud);
        briefing.SetActive(true);
        OnDayChanged();
        OnResourcesChanged();
    }

    public void BeginShift()
    {
        if (!IsBriefingOpen || !game.IsActive)
            return;

        briefing.SetActive(false);
        inputPause.Resume(player, interaction, interactionHud, true);
    }

    public string DayTitle(int day) => content.GetDay(day)?.title;

    private void LateUpdate()
    {
        bool showGameplayNarrative = game.IsActive && !IsBriefingOpen && !terminal.IsOpen && interaction.GameplayInputEnabled;
        SurvivorNPC available = showGameplayNarrative ? survivors.InspectableSurvivor : null;
        if (!ReferenceEquals(displayedSurvivor, available))
        {
            displayedSurvivor = available;
            survivorDialogue.Present(available != null ? available.Profile : null);
        }

        if (!showGameplayNarrative)
        {
            radio.SetActive(false);
            return;
        }

        if (radioRemaining <= 0f && transmissions.TryDequeue(out var next))
        {
            sender.text = content.Sender;
            subject.text = next.Title;
            showingScannerRecommendation = next.DayTwoCompletion && !camp.ScannerUnlocked;
            message.text = next.DayTwoCompletion && camp.ScannerUnlocked ? content.ScannerOwnedCompletion : next.Body;
            radioRemaining = content.DisplaySeconds;
            if (radioAudio != null)
            {
                if (radioCue != null) radioAudio.PlayOneShot(radioCue, 0.45f);
                if (radioTexture != null) radioAudio.PlayOneShot(radioTexture, 0.11f);
            }
        }

        if (radioRemaining > 0f && showingScannerRecommendation && camp.ScannerUnlocked)
        {
            showingScannerRecommendation = false;
            message.text = content.ScannerOwnedCompletion;
        }

        radio.SetActive(radioRemaining > 0f);
        radioRemaining = Mathf.Max(0f, radioRemaining - Time.unscaledDeltaTime);
    }

    private void OnDayChanged()
    {
        int day = days.CurrentDay;
        NarrativeContent.DayStory story = content.GetDay(day);
        if (!game.IsActive || story == null)
            return;

        if (announcedDay != day)
        {
            announcedDay = day;
            Enqueue($"Day {day} — {story.title}", story.opening);
        }

        if (days.IsBatchComplete && announcedCompletion != day)
        {
            announcedCompletion = day;
            Enqueue($"Day {day} — Screening complete", story.completion, day == 2);
        }
    }

    private void OnResourcesChanged()
    {
        if (!game.IsActive || announcedResearch || camp.Research < 100)
            return;

        announcedResearch = true;
        Enqueue("Vaccine research complete", content.ResearchComplete);
    }

    private void OnSurvivorProcessed(SurvivorDecisionResult result)
    {
        bool admitted = result.Decision == SurvivorDecision.Admit;
        if (result.Profile.IsInfected)
        {
            if (admitted)
            {
                InfectedAdmitted++;
                Enqueue("Containment breach", content.Breach);
            }
            else InfectedRejected++;
        }
        else if (admitted) HealthyAdmitted++;
        else HealthyRejected++;
    }

    private void OnSuppliesCollected() => SuppliesCollected++;

    private void Enqueue(string title, string body, bool dayTwoCompletion = false)
    {
        if (game.IsActive && !string.IsNullOrWhiteSpace(body))
            transmissions.Enqueue((title, body, dayTwoCompletion));
    }

    private void OnGameStateChanged()
    {
        if (game.IsActive)
            return;

        briefing.SetActive(false);
        survivorDialogue.Present(null);
        displayedSurvivor = null;
        radio.SetActive(false);
        transmissions.Clear();
        radioRemaining = 0f;
    }
}
