using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-50)]
public sealed class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private PlayerController player = null;
    [SerializeField] private PlayerInteraction interaction = null;
    [SerializeField] private GameManager game = null;
    [SerializeField] private CampManagementUI terminal = null;
    [SerializeField] private NarrativeManager narrative = null;
    [SerializeField] private GameObject interactionHud = null;
    [SerializeField] private GameObject menu = null;
    [SerializeField] private SettingsUI settings = null;
    [SerializeField] private GameObject controls = null;
    [SerializeField] private GameObject confirmation = null;

    private readonly GameplayInputPause inputPause = new GameplayInputPause();
    private GameObject currentPanel;
    private string confirmedScene;
    private float previousTimeScale;
    public bool IsPaused { get; private set; }

    private void OnEnable() => game.StateChanged += OnGameStateChanged;

    private void OnDisable()
    {
        if (game != null)
            game.StateChanged -= OnGameStateChanged;
        if (IsPaused)
        {
            if (game != null && game.IsActive && !SceneTransitions.IsLoading && player != null &&
                player.isActiveAndEnabled && interaction != null && interactionHud != null)
                inputPause.Resume(player, interaction, interactionHud, true);
            Time.timeScale = SceneTransitions.IsLoading ? 1f : previousTimeScale;
            IsPaused = false;
        }
    }

    private void Update()
    {
        if (!Application.isFocused || SceneTransitions.IsLoading || !game.IsActive ||
            narrative.IsBriefingOpen || Keyboard.current?.escapeKey.wasPressedThisFrame != true)
            return;

        // Resolve exactly one destination for each press, including the terminal's close.
        if (terminal.IsOpen)
            terminal.Close();
        else if (currentPanel == menu)
            Resume();
        else if (IsPaused)
            Back();
        else if (interaction.InteractionEnabled)
            Open();
    }

    private void Open()
    {
        previousTimeScale = Time.timeScale;
        inputPause.Suspend(player, interaction, interactionHud);
        Time.timeScale = 0f;
        IsPaused = true;
        Show(menu);
    }

    public void Resume()
    {
        if (currentPanel != menu || SceneTransitions.IsLoading)
            return;

        Show(null);
        Time.timeScale = previousTimeScale;
        IsPaused = false;
        if (game.IsActive)
            inputPause.Resume(player, interaction, interactionHud, true);
    }

    public void OpenSettings() => ShowFromMenu(settings.gameObject);
    public void OpenControls() => ShowFromMenu(controls);
    public void Back() { if (IsPaused && !SceneTransitions.IsLoading) Show(menu); }
    public void RequestRestart() => ConfirmScene(SceneTransitions.Campaign);
    public void RequestMainMenu() => ConfirmScene(SceneTransitions.MainMenu);
    public void Quit() { if (currentPanel == menu) SceneTransitions.Quit(); }

    public void Confirm()
    {
        if (currentPanel == confirmation)
            SceneTransitions.Load(confirmedScene);
    }

    private void ConfirmScene(string scene)
    {
        if (currentPanel != menu)
            return;
        confirmedScene = scene;
        Show(confirmation);
    }

    private void ShowFromMenu(GameObject panel)
    {
        if (currentPanel == menu)
            Show(panel);
    }

    private void Show(GameObject panel)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        if (currentPanel != null)
            currentPanel.SetActive(false);
        currentPanel = panel;
        if (currentPanel != null)
            currentPanel.SetActive(true);
    }

    private void OnGameStateChanged()
    {
        if (!game.IsActive && IsPaused)
        {
            Time.timeScale = previousTimeScale;
            IsPaused = false;
            Show(null);
        }
    }
}
