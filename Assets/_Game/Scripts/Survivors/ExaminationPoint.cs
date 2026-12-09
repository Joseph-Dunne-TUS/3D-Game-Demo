using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public sealed class ExaminationPoint : MonoBehaviour, IInteractable
{
    [Serializable]
    private sealed class SymptomIndicator
    {
        public SymptomType symptom = SymptomType.None;
        public GameObject visual = null;
    }

    [SerializeField] private BodyRegion region = BodyRegion.Head;
    [SerializeField] private SurvivorNPC survivor = null;
    [SerializeField] private SymptomIndicator[] indicators = Array.Empty<SymptomIndicator>();

    private string prompt;
    public BodyRegion Region => region;
    public string InteractionPrompt => prompt;

    private void Awake()
    {
        prompt = $"[E] Examine {SurvivorNPC.RegionLabel(region)}";
        if (survivor == null)
            survivor = GetComponentInParent<SurvivorNPC>();
    }

    public bool CanInteract(PlayerInteraction player) => isActiveAndEnabled && survivor != null && survivor.IsAvailable;

    public void Interact(PlayerInteraction player)
    {
        if (CanInteract(player))
            survivor.Examine(region);
    }

    internal void RefreshIndicators()
    {
        foreach (SymptomIndicator indicator in indicators)
        {
            if (indicator != null && indicator.visual != null)
                indicator.visual.SetActive(survivor != null && survivor.IsSymptomVisible(region, indicator.symptom));
        }
    }
}
