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
    private Transform originalParent;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private BoxCollider hitbox;
    private Vector3 originalSize;
    private Renderer[] markers;
    private Vector3[] originalMarkerPositions;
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

    internal void AlignTo(Transform anchor, Vector3 size, Vector3[] markerPositions)
    {
        if (hitbox == null)
        {
            originalParent = transform.parent;
            originalPosition = transform.localPosition;
            originalRotation = transform.localRotation;
            hitbox = GetComponent<BoxCollider>();
            originalSize = hitbox.size;
            markers = GetComponentsInChildren<Renderer>(true);
            originalMarkerPositions = new Vector3[markers.Length];
            for (int i = 0; i < markers.Length; i++)
                originalMarkerPositions[i] = markers[i].transform.localPosition;
        }

        transform.SetParent(anchor != null ? anchor : originalParent, false);
        transform.SetLocalPositionAndRotation(anchor != null ? Vector3.zero : originalPosition,
            anchor != null ? Quaternion.identity : originalRotation);
        hitbox.size = anchor != null ? size : originalSize;
        bool useFit = anchor != null && markerPositions != null && markerPositions.Length == markers.Length;
        for (int i = 0; i < markers.Length; i++)
            markers[i].transform.localPosition = useFit ? markerPositions[i] : originalMarkerPositions[i];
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
