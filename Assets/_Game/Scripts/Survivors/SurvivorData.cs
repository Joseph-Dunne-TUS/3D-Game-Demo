using System;
using UnityEngine;

public enum BodyRegion { Head, Neck, LeftArm, RightArm, Torso }

public enum SymptomType { None, BiteMark, Scratch, Bruising, BloodshotEyes, SkinDiscoloration }

[Serializable]
public sealed class RegionalSymptom
{
    [SerializeField] private BodyRegion region = BodyRegion.Head;
    [SerializeField] private SymptomType symptom = SymptomType.None;

    public BodyRegion Region => region;
    public SymptomType Symptom => symptom;
}

[CreateAssetMenu(menuName = "Border Isolation/Survivor Profile")]
public sealed class SurvivorData : ScriptableObject
{
    [SerializeField] private string displayName = "Survivor";
    [SerializeField] private bool infected = false;
    [SerializeField, Min(1)] private int startingHealth = 100;
    [SerializeField] private float temperature = 36.8f;
    [SerializeField] private RegionalSymptom[] symptoms = Array.Empty<RegionalSymptom>();
    [SerializeField, TextArea] private string dialogue = "";
    [SerializeField] private string background = "";
    [SerializeField] private SurvivorVisualRig visualPrefab = null;

    public string DisplayName => displayName;
    public bool IsInfected => infected;
    public int StartingHealth => startingHealth;
    public float Temperature => temperature;
    public string Dialogue => dialogue;
    public string Background => background;
    public SurvivorVisualRig VisualPrefab => visualPrefab;

    public bool HasSymptom(BodyRegion region, SymptomType symptom)
    {
        if (symptom == SymptomType.None)
            return false;

        foreach (RegionalSymptom entry in symptoms)
        {
            if (entry != null && entry.Region == region && entry.Symptom == symptom)
                return true;
        }

        return false;
    }
}
