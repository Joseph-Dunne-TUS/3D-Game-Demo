using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampHUD : MonoBehaviour
{
    [SerializeField] private CampManager camp = null;
    [SerializeField] private DayManager days = null;
    [SerializeField] private GameManager game = null;
    [SerializeField] private CampManagementUI terminal = null;
    [SerializeField] private GameObject panel = null;
    [SerializeField] private TMP_Text resources = null;
    [SerializeField] private TMP_Text objective = null;
    [SerializeField] private NarrativeManager narrative = null;

    private void OnEnable()
    {
        camp.ResourcesChanged += Refresh;
        days.DayChanged += Refresh;
        game.StateChanged += Refresh;
        terminal.VisibilityChanged += Refresh;
    }

    private void OnDisable()
    {
        camp.ResourcesChanged -= Refresh;
        days.DayChanged -= Refresh;
        game.StateChanged -= Refresh;
        terminal.VisibilityChanged -= Refresh;
    }

    private void Start() => Refresh();

    private void Refresh()
    {
        panel.SetActive(game.IsActive && !terminal.IsOpen);
        objective.transform.parent.gameObject.SetActive(game.IsActive && !terminal.IsOpen);
        if (!panel.activeSelf)
            return;

        string title = narrative != null ? narrative.DayTitle(days.CurrentDay) : null;
        string day = string.IsNullOrEmpty(title) ? $"Day {days.CurrentDay}" : $"Day {days.CurrentDay} — {title}";
        resources.text = $"{day} · {days.TimeOfDay}\nFunding {camp.Funding}  •  Population {camp.Population}\nFood {camp.Food}  •  Medicine {camp.Medicine}\nStability {camp.Stability}%  •  Vaccine {camp.Research}%";
        objective.text = days.Objective;
    }
}
