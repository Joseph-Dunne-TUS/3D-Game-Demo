using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SurvivorVisualRig : MonoBehaviour
{
    [Serializable]
    private struct RegionAlignment
    {
        public BodyRegion region;
        public Transform anchor;
        public Vector3 colliderSize;
        public Vector3[] markerPositions;
    }

    [SerializeField] private RegionAlignment[] regions = Array.Empty<RegionAlignment>();

    internal void Align(ExaminationPoint[] points)
    {
        foreach (ExaminationPoint point in points)
        {
            foreach (RegionAlignment alignment in regions)
            {
                if (alignment.region != point.Region || alignment.anchor == null)
                    continue;

                point.AlignTo(alignment.anchor, alignment.colliderSize, alignment.markerPositions);
                break;
            }
        }
    }
}
