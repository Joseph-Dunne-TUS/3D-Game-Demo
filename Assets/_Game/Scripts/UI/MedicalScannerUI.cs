using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MedicalScannerUI : MonoBehaviour
{
    [SerializeField] private GameObject panel = null;
    [SerializeField] private TMP_Text display = null;
    [SerializeField, Min(0f)] private float feedbackSeconds = 1.4f;
    private float feedbackUntil;
    private string status;

    public static string Reading(float? temperature) => temperature.HasValue
        ? $"{temperature.Value:F1} °C · {(temperature.Value >= 38f ? "Elevated" : "Normal")}" : "Not scanned";

    public void Show(bool owned, bool equipped, float? temperature)
    {
        status = !owned ? "Medical scanner · Available at the camp terminal"
            : !equipped ? "Medical scanner · [3] Equip"
            : $"[3] Holster  ·  [Left click] Scan\n{Reading(temperature)}";
        feedbackUntil = 0f;
        display.text = status;
        panel.SetActive(true);
    }

    public void Hide() => panel.SetActive(false);

    public void ShowNoTarget()
    {
        feedbackUntil = Time.unscaledTime + feedbackSeconds;
        display.text = "No valid target · Aim at a nearby head or torso";
    }

    private void Update()
    {
        if (feedbackUntil <= 0f || Time.unscaledTime < feedbackUntil)
            return;

        feedbackUntil = 0f;
        display.text = status;
    }
}
