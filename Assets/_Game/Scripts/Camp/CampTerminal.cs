using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampTerminal : MonoBehaviour, IInteractable
{
    [SerializeField] private CampManagementUI management = null;

    public string InteractionPrompt => "[E] Use Camp Terminal";
    public bool CanInteract(PlayerInteraction player) => isActiveAndEnabled && management != null && management.CanOpen;

    public void Interact(PlayerInteraction player)
    {
        if (CanInteract(player))
            management.Open();
    }
}
