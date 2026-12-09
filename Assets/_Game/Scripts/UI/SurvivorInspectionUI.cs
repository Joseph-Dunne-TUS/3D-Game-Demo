using System.Text;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SurvivorInspectionUI : MonoBehaviour
{
    [SerializeField] private GameObject inspectionPanel = null;
    [SerializeField] private TMP_Text survivorHeading = null;
    [SerializeField] private TMP_Text findings = null;
    [SerializeField] private TMP_Text feedback = null;
    [SerializeField] private TMP_Text batchComplete = null;
    [SerializeField] private TMP_Text temperature = null;

    private static readonly BodyRegion[] Regions = (BodyRegion[])System.Enum.GetValues(typeof(BodyRegion));
    private readonly StringBuilder findingsText = new StringBuilder(240);
    private float feedbackUntil;

    public void ShowSurvivor(SurvivorNPC survivor, int number, int batchSize)
    {
        survivorHeading.text = $"{survivor.Profile.DisplayName}  ·  {number}/{batchSize}";
        RefreshFindings(survivor);
    }

    public void RefreshFindings(SurvivorNPC survivor)
    {
        findingsText.Clear();
        foreach (BodyRegion region in Regions)
        {
            if (findingsText.Length > 0)
                findingsText.AppendLine();

            findingsText.Append(SurvivorNPC.RegionLabel(region)).Append(": ").Append(survivor.GetExaminationResult(region));
        }

        findings.text = findingsText.ToString();
        if (temperature != null)
            temperature.text = $"Temperature: {MedicalScannerUI.Reading(survivor.MeasuredTemperature)}";
    }

    public void SetInspectionVisible(bool visible)
    {
        if (inspectionPanel != null && inspectionPanel.activeSelf != visible)
            inspectionPanel.SetActive(visible);
    }

    public void ShowDecision(SurvivorDecisionResult result, float duration)
    {
        string action = result.Decision == SurvivorDecision.Admit ? "Admitted" : "Rejected";
        string accuracy = result.IsCorrect ? "Correct" : "Incorrect";
        string status = result.Profile.IsInfected ? "Infected" : "Healthy";
        feedback.text = $"{accuracy} · {action} {result.Profile.DisplayName} ({status})";
        feedbackUntil = Time.unscaledTime + duration;
        feedback.gameObject.SetActive(duration > 0);
    }

    public void ShowBatchComplete(int processed, int correct)
    {
        batchComplete.text = $"Batch complete · {correct}/{processed} correct";
        batchComplete.gameObject.SetActive(true);
    }

    public void AppendCampImpact(int fundingDelta, int stabilityDelta, bool outbreak)
    {
        string prefix = outbreak ? "Outbreak · " : string.Empty;
        string stability = stabilityDelta == 0 ? string.Empty : $" · {stabilityDelta:+0;-0} stability";
        feedback.text = $"{prefix}{feedback.text}\n{fundingDelta:+0;-0;0} funding{stability}";
    }

    public void ResetBatch()
    {
        SetInspectionVisible(false);
        feedback.gameObject.SetActive(false);
        batchComplete.gameObject.SetActive(false);
        if (temperature != null)
            temperature.text = "Temperature: Not scanned";
    }

    private void Update()
    {
        if (feedback != null && feedback.gameObject.activeSelf && Time.unscaledTime >= feedbackUntil)
            feedback.gameObject.SetActive(false);
    }
}
