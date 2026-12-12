using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GameResultUI : MonoBehaviour
{
    [SerializeField] private GameObject panel = null;
    [SerializeField] private TMP_Text heading = null;
    [SerializeField] private TMP_Text details = null;
    [SerializeField] private TMP_Text outcome = null;
    [SerializeField] private TMP_Text story = null;
    [SerializeField] private NarrativeContent content = null;
    [SerializeField] private NarrativeManager narrative = null;
    private bool pendingStatistics;

    public void Show(CampGameState state, CampEnding reason, string fallback, int days, int processed, int correct, CampManager camp)
    {
        string status = state == CampGameState.Victory ? "Victory" : "Defeat";
        NarrativeContent.Ending ending = content != null ? content.GetEnding(reason) : null;
        heading.text = ending?.title ?? status;
        if (outcome != null) outcome.text = $"FINAL CHECKPOINT REPORT  /  {status.ToUpperInvariant()}";
        if (story != null)
        {
            story.textWrappingMode = TextWrappingModes.Normal;
            story.overflowMode = TextOverflowModes.Truncate;
            story.text = ending?.story ?? fallback;
        }

        string lead = story == null ? $"{fallback}\n\n" : string.Empty;
        details.text = $"{lead}Days completed  {days}\nSurvivors processed  {processed}\nCorrect decisions  {correct}\nFinal population  {camp.Population}\nRemaining funding  {camp.Funding}\nCamp stability  {camp.Stability}%\nVaccine research  {camp.Research}%";
        pendingStatistics = narrative != null;
        panel.SetActive(true);
    }

    private void LateUpdate()
    {
        if (!pendingStatistics)
            return;

        // A fatal admission can open the result before every decision listener has run.
        pendingStatistics = false;
        details.text += $"\nIncorrect decisions  {narrative.IncorrectDecisions}\nHealthy admitted  {narrative.HealthyAdmitted}\nContainment breaches  {narrative.InfectedAdmitted}\nSupplies collected  {narrative.SuppliesCollected}";
    }

    public void Restart()
    {
        if (panel.activeSelf)
            SceneTransitions.Load(SceneTransitions.Campaign);
    }

    public void MainMenu()
    {
        if (panel.activeSelf)
            SceneTransitions.Load(SceneTransitions.MainMenu);
    }
}
