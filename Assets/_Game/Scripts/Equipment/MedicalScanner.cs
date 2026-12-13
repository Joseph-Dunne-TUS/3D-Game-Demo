using UnityEngine;
using System;

[DisallowMultipleComponent]
public sealed class MedicalScanner : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float scanDistance = 3f;
    [SerializeField, Min(0f)] private float cooldown = 0.3f;
    [SerializeField] private GameObject visuals = null;
    [SerializeField] private ScannerVisualMotion visualMotion = null;
    private float nextScanTime;
    public event Action SuccessfullyScanned;

    internal void SetVisible(bool visible, bool easeOut = false)
    {
        if (visualMotion != null)
        {
            visualMotion.Present(visuals, visible, easeOut);
            return;
        }
        if (visuals != null && visuals.activeSelf != visible)
            visuals.SetActive(visible);
    }

    internal bool TryScan(PlayerInteraction interaction, SurvivorNPC activeSurvivor, out bool foundTarget)
    {
        foundTarget = false;
        if (!interaction.GameplayInputEnabled || Time.unscaledTime < nextScanTime)
            return false;

        nextScanTime = Time.unscaledTime + cooldown;
        if (visualMotion != null)
            visualMotion.PlayScan();
        Collider hit = interaction.RaycastFromView(scanDistance);
        foundTarget = activeSurvivor != null && activeSurvivor.IsAvailable && hit != null &&
            hit.transform.IsChildOf(activeSurvivor.transform) && activeSurvivor.TryMeasureTemperature();
        if (foundTarget) SuccessfullyScanned?.Invoke();
        return true;
    }
}
