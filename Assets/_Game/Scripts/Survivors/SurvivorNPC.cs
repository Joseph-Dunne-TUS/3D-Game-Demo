using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SurvivorNPC : MonoBehaviour
{
    [SerializeField] private ExaminationPoint[] examinationPoints = Array.Empty<ExaminationPoint>();
    [SerializeField] private Transform processingTarget = null;
    [SerializeField] private Transform fallbackVisual = null;

    private static readonly SymptomType[] Symptoms = (SymptomType[])Enum.GetValues(typeof(SymptomType));
    private int examinedRegions;
    private SurvivorVisualRig currentVisual;

    public SurvivorData Profile { get; private set; }
    public int Health { get; private set; }
    public float? MeasuredTemperature { get; private set; }
    public bool IsProcessed { get; private set; }
    public bool IsAvailable => isActiveAndEnabled && Profile != null && !IsProcessed;
    public Vector3 ProcessingPosition => processingTarget != null ? processingTarget.position : transform.position;

    public event Action ExaminationChanged;
    public event Action RegionExamined;

    public void Initialize(SurvivorData profile)
    {
        Profile = profile;
        Health = profile != null ? profile.StartingHealth : 0;
        IsProcessed = false;
        MeasuredTemperature = null;
        examinedRegions = 0;
        if (currentVisual != null)
        {
            foreach (ExaminationPoint point in examinationPoints)
                point.AlignTo(null, default, null);
            currentVisual.gameObject.SetActive(false);
            Destroy(currentVisual.gameObject);
        }

        currentVisual = profile != null && profile.VisualPrefab != null
            ? Instantiate(profile.VisualPrefab, transform, false)
            : null;
        if (fallbackVisual != null)
            fallbackVisual.gameObject.SetActive(currentVisual == null);
        if (currentVisual != null)
            currentVisual.Align(examinationPoints);

        foreach (ExaminationPoint point in examinationPoints)
            point.RefreshIndicators();
    }

    public void Examine(BodyRegion region)
    {
        if (!IsAvailable || IsExamined(region))
            return;

        examinedRegions |= 1 << (int)region;
        foreach (ExaminationPoint point in examinationPoints)
        {
            if (point.Region == region)
                point.RefreshIndicators();
        }

        ExaminationChanged?.Invoke();
        RegionExamined?.Invoke();
    }

    public bool IsExamined(BodyRegion region) => (examinedRegions & (1 << (int)region)) != 0;

    internal bool TryMeasureTemperature()
    {
        if (!IsAvailable)
            return false;

        if (!MeasuredTemperature.HasValue)
        {
            MeasuredTemperature = Profile.Temperature;
            ExaminationChanged?.Invoke();
        }

        return true;
    }

    public bool IsSymptomVisible(BodyRegion region, SymptomType symptom) =>
        IsExamined(region) && Profile != null && Profile.HasSymptom(region, symptom);

    public string GetExaminationResult(BodyRegion region)
    {
        if (!IsExamined(region))
            return "Not examined";

        string result = null;
        foreach (SymptomType symptom in Symptoms)
        {
            if (IsSymptomVisible(region, symptom))
                result = result == null ? SymptomLabel(symptom) : $"{result}, {SymptomLabel(symptom)}";
        }

        return result ?? "No visible injury";
    }

    internal bool TryMarkProcessed()
    {
        if (!IsAvailable)
            return false;

        IsProcessed = true;
        return true;
    }

    public static string RegionLabel(BodyRegion region) => region switch
    {
        BodyRegion.LeftArm => "Left Arm",
        BodyRegion.RightArm => "Right Arm",
        _ => region.ToString()
    };

    private static string SymptomLabel(SymptomType symptom) => symptom switch
    {
        SymptomType.BiteMark => "Bite mark",
        SymptomType.Scratch => "Scratch",
        SymptomType.Bruising => "Bruising",
        SymptomType.BloodshotEyes => "Bloodshot eyes",
        SymptomType.SkinDiscoloration => "Skin discoloration",
        _ => "No visible injury"
    };
}
