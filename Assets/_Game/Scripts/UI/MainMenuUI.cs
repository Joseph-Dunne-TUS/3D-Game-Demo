using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class MainMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject home = null;
    [SerializeField] private SettingsUI settings = null;
    [SerializeField] private GameObject controls = null;
    [SerializeField] private GameObject credits = null;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Back();
    }

    public void StartGame() => SceneTransitions.Load(SceneTransitions.Campaign);
    public void Quit() => SceneTransitions.Quit();
    public void OpenSettings() => Show(settings.gameObject);
    public void OpenControls() => Show(controls);
    public void OpenCredits() => Show(credits);
    public void Back() => Show(home);

    private void Show(GameObject active)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        home.SetActive(home == active);
        settings.gameObject.SetActive(settings.gameObject == active);
        controls.SetActive(controls == active);
        credits.SetActive(credits == active);
    }
}
