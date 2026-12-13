using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampaignAudio : MonoBehaviour
{
    [SerializeField] private AudioLibrary library;
    [SerializeField] private PlayerHealth player;
    [SerializeField] private PlayerInteraction interaction;
    [SerializeField] private GameManager game;
    [SerializeField] private DayManager days;
    [SerializeField] private CampManager camp;
    [SerializeField] private PauseMenuUI pause;
    [SerializeField] private CampManagementUI terminal;
    [SerializeField] private NarrativeManager narrative;
    [SerializeField] private SurvivorManager survivors;
    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private MedicalScanner scanner;
    [SerializeField] private SupplyCrate[] crates;

    [Header("Outputs")]
    [SerializeField] private AudioSource gameplay;
    [SerializeField] private AudioSource character;
    [SerializeField] private AudioSource terminalOutput;
    [SerializeField] private AudioSource radio;
    [SerializeField] private AudioSource result;
    [SerializeField] private AudioSource street;
    [SerializeField] private AudioSource wind;
    [SerializeField] private AudioSource generator;
    [SerializeField] private AudioSource sirens;
    [SerializeField] private AudioSource breathing;
    [SerializeField] private AudioSource heartbeat;
    [SerializeField] private AudioSource music;
    [Header("Atmosphere")]
    [SerializeField, Range(0f, 1f)] private float streetVolume = 0.19f;
    [SerializeField, Range(0f, 1f)] private float protectedStreetMix = 0.65f;
    [SerializeField, Range(0f, 1f)] private float generatorVolume = 0.22f;
    [SerializeField, Range(0f, 1f)] private float windVolume = 0.12f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.12f;
    [SerializeField, Range(0f, 1f)] private float sirenVolume = 0.29f;
    [SerializeField, Range(1, 100)] private int lowHealthThreshold = 30;

    private SurvivorNPC audibleSurvivor;
    private float streetBlend;
    private float nightBlend = 0.75f;
    private int lastDay;
    private bool batchAnnounced;
    private bool researchAnnounced;
    private int researchCueFrame = -1;
    private bool worldWasEnabled;
    private bool ambiencePaused;

    public bool WorldAudioEnabled => isActiveAndEnabled && game != null && game.IsActive &&
        interaction != null && interaction.InteractionEnabled && Time.timeScale > 0f && !SceneTransitions.IsLoading;

    private void OnEnable()
    {
        player.HealthChanged += HealthChanged;
        player.MedicineUsed += Healed;
        equipment.ScannerToggled += ScannerToggled;
        scanner.SuccessfullyScanned += Scanned;
        terminal.VisibilityChanged += TerminalVisibility;
        terminal.PurchaseCompleted += Purchase;
        survivors.SurvivorProcessed += Processed;
        days.DayChanged += DayChanged;
        camp.ResourcesChanged += ResourcesChanged;
        game.StateChanged += GameEnded;
        foreach (SupplyCrate crate in crates)
            if (crate != null) crate.Collected += Supplies;
    }

    private void OnDisable()
    {
        player.HealthChanged -= HealthChanged;
        player.MedicineUsed -= Healed;
        equipment.ScannerToggled -= ScannerToggled;
        scanner.SuccessfullyScanned -= Scanned;
        terminal.VisibilityChanged -= TerminalVisibility;
        terminal.PurchaseCompleted -= Purchase;
        survivors.SurvivorProcessed -= Processed;
        days.DayChanged -= DayChanged;
        camp.ResourcesChanged -= ResourcesChanged;
        game.StateChanged -= GameEnded;
        foreach (SupplyCrate crate in crates)
            if (crate != null) crate.Collected -= Supplies;
        TrackSurvivor(null);
    }

    private void LateUpdate()
    {
        bool world = WorldAudioEnabled;
        TrackSurvivor(survivors.ActiveSurvivor);
        if (worldWasEnabled && !world)
            StopWorldEffects();
        worldWasEnabled = world;

        bool paused = pause.IsPaused;
        bool atmosphere = !paused && game.IsActive && !SceneTransitions.IsLoading;
        if (ambiencePaused != paused)
        {
            ambiencePaused = paused;
            SetAmbientPaused(street, paused);
            SetAmbientPaused(wind, paused);
            SetAmbientPaused(generator, paused);
            SetAmbientPaused(sirens, paused);
        }
        float delta = Time.unscaledDeltaTime;
        streetBlend = Mathf.MoveTowards(streetBlend, player.IsProtected ? 0f : 1f, delta * 0.65f);
        float tone = days.TimeOfDay == CampTimeOfDay.Night ? 1.12f : days.TimeOfDay == CampTimeOfDay.Evening ? 0.92f : 0.72f;
        nightBlend = Mathf.MoveTowards(nightBlend, tone, delta * 0.27f);
        float duck = terminal.IsOpen ? 0.52f : narrative.IsBriefingOpen ? 0.65f : 1f;
        if (!paused)
        {
            Loop(street, library.street, atmosphere, streetVolume * Mathf.Lerp(protectedStreetMix, 1f, streetBlend) * nightBlend * duck);
            Loop(wind, library.campWind, atmosphere, windVolume * (1f - streetBlend) * duck);
            Loop(generator, library.generator, atmosphere, generatorVolume * duck);
            Loop(sirens, library.sirens, atmosphere, sirenVolume * duck);
        }

        Loop(breathing, library.survivorBreathing, world && audibleSurvivor != null, 0.10f);
        Loop(heartbeat, library.lowHealth, world && player.CurrentHealth <= lowHealthThreshold, 0.28f);
        AudioClip score = game.State == CampGameState.Active ? library.campaignMusic :
            game.State == CampGameState.Victory ? library.victoryMusic : library.defeatMusic;
        Loop(music, score, !SceneTransitions.IsLoading, musicVolume * (paused ? 0.32f : 1f));
    }

    private static void SetAmbientPaused(AudioSource source, bool paused)
    {
        if (paused) source.Pause();
        else source.UnPause();
    }

    private static void Loop(AudioSource source, AudioClip clip, bool active, float targetVolume)
    {
        if (source.clip != clip)
        {
            source.Stop();
            source.clip = clip;
            source.volume = 0f;
        }

        if (!active || clip == null)
        {
            if (source.isPlaying)
                source.Stop();
            source.volume = 0f;
            return;
        }

        if (!source.isPlaying)
        {
            source.loop = true;
            source.Play();
        }

        source.volume = Mathf.MoveTowards(source.volume, targetVolume, Time.unscaledDeltaTime * 0.22f);
    }

    private void TrackSurvivor(SurvivorNPC survivor)
    {
        if (ReferenceEquals(survivor, audibleSurvivor))
            return;

        if (audibleSurvivor != null) audibleSurvivor.RegionExamined -= Examined;
        audibleSurvivor = survivor;
        if (audibleSurvivor != null) audibleSurvivor.RegionExamined += Examined;
        breathing.Stop();
    }

    private void StopWorldEffects()
    {
        gameplay.Stop();
        character.Stop();
        radio.Stop();
        breathing.Stop();
        heartbeat.Stop();
    }

    private void HealthChanged(int before, int after)
    {
        if (after < before)
            Cue(after == 0 ? result : character, library.hurt, 0.55f);
    }

    private void Healed() => Cue(character, library.heal, 0.52f);

    private void ScannerToggled(bool equipped) => Cue(gameplay, equipped ? library.equip : library.holster, 0.34f);
    private void Scanned() => Cue(gameplay, library.scan, 0.48f);
    private void Examined() => Cue(gameplay, library.examine, 0.24f);
    private void Supplies() => Cue(gameplay, library.supplies, 0.50f);

    private void TerminalVisibility()
    {
        if (game.IsActive)
        {
            if (terminal.IsOpen) StopWorldEffects();
            Cue(terminalOutput, library.terminalClick, 0.38f);
        }
    }

    private void Purchase(bool succeeded)
    {
        if (!succeeded || researchCueFrame != Time.frameCount)
            Cue(terminalOutput, succeeded ? library.terminalPurchase : library.terminalError, 0.44f);
    }

    private void Processed(SurvivorDecisionResult decision)
    {
        bool admit = decision.Decision == SurvivorDecision.Admit;
        if (admit && decision.Profile.IsInfected)
            Cue(game.IsActive ? gameplay : result, library.breach, 0.52f);
        else
            Cue(gameplay, admit ? library.admit : library.reject, 0.45f);
    }

    private void DayChanged()
    {
        if (lastDay != days.CurrentDay)
        {
            if (lastDay > 0)
                Cue(terminalOutput, library.nextDay, 0.42f);
            lastDay = days.CurrentDay;
            batchAnnounced = false;
        }

        if (days.IsBatchComplete && !batchAnnounced)
        {
            batchAnnounced = true;
            Cue(gameplay, library.shiftComplete, 0.44f);
        }
    }

    private void ResourcesChanged()
    {
        if (camp.Research < 100 || researchAnnounced || !game.IsActive)
            return;

        researchAnnounced = true;
        if (library.research != null)
            researchCueFrame = Time.frameCount;
        Cue(terminalOutput, library.research, 0.42f);
    }

    private void GameEnded()
    {
        StopWorldEffects();
        terminalOutput.Stop();
        sirens.Stop();
        AudioClip cue = game.State == CampGameState.Victory ? library.victory :
            game.Ending == CampEnding.PlayerDeath ? library.death : library.defeat;
        Cue(result, cue, 0.54f);
    }

    private static void Cue(AudioSource output, AudioClip clip, float volume)
    {
        if (output != null && clip != null)
            output.PlayOneShot(clip, volume);
    }
}
