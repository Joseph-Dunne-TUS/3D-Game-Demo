using UnityEngine;

[DisallowMultipleComponent]
public sealed class MedicalScanner : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float scanDistance = 3f;
    [SerializeField, Min(0f)] private float cooldown = 0.3f;
    [SerializeField] private GameObject visuals = null;
    private float nextScanTime;

    internal void SetVisible(bool visible)
    {
        if (visuals != null && visuals.activeSelf != visible)
            visuals.SetActive(visible);
    }

    internal bool TryScan(PlayerInteraction interaction, SurvivorNPC activeSurvivor, out bool foundTarget)
    {
        foundTarget = false;
        if (!interaction.GameplayInputEnabled || Time.unscaledTime < nextScanTime)
            return false;

        nextScanTime = Time.unscaledTime + cooldown;
        Collider hit = interaction.RaycastFromView(scanDistance);
        foundTarget = activeSurvivor != null && activeSurvivor.IsAvailable && hit != null &&
            hit.transform.IsChildOf(activeSurvivor.transform) && activeSurvivor.TryMeasureTemperature();
        return true;
    }
}
