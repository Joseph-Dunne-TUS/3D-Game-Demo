using System;
using UnityEngine;

public enum CampPurchase { Food, Medicine, Treatment, Research, Scanner }

[DisallowMultipleComponent]
public sealed class CampManager : MonoBehaviour
{
    [SerializeField] private SurvivorManager survivors = null;
    [SerializeField] private SurvivorInspectionUI survivorUI = null;
    [Header("Starting resources")]
    [SerializeField, Min(0)] private int startingFunding = 300;
    [SerializeField, Min(0)] private int startingPopulation = 5;
    [SerializeField, Min(0)] private int startingFood = 15;
    [SerializeField, Min(0)] private int startingMedicine = 5;
    [SerializeField, Range(0, 100)] private int startingStability = 100;
    [SerializeField, Range(0, 100)] private int startingResearch = 0;
    [SerializeField] private bool startingScannerUnlocked = false;
    [Header("Purchases")]
    [SerializeField, Min(0)] private int foodCost = 50;
    [SerializeField, Min(1)] private int foodReward = 10;
    [SerializeField, Min(0)] private int medicineCost = 75;
    [SerializeField, Min(1)] private int medicineReward = 5;
    [SerializeField, Min(0)] private int treatmentCost = 2;
    [SerializeField, Min(1)] private int treatmentReward = 20;
    [SerializeField, Min(0)] private int researchCost = 200;
    [SerializeField, Min(1)] private int researchReward = 25;
    [SerializeField, Min(0)] private int scannerCost = 200;

    public int Funding { get; private set; }
    public int Population { get; private set; }
    public int Food { get; private set; }
    public int Medicine { get; private set; }
    public int Stability { get; private set; }
    public int Research { get; private set; }
    public bool ScannerUnlocked { get; private set; }
    public int ScannerCost => scannerCost;
    public bool IsOperational { get; private set; }
    internal bool LastDecisionCausedOutbreak { get; private set; }
    public event Action ResourcesChanged;

    private void Awake()
    {
        Funding = Mathf.Max(0, startingFunding);
        Population = Mathf.Max(0, startingPopulation);
        Food = Mathf.Max(0, startingFood);
        Medicine = Mathf.Max(0, startingMedicine);
        Stability = Mathf.Clamp(startingStability, 0, 100);
        Research = Mathf.Clamp(startingResearch, 0, 100);
        ScannerUnlocked = startingScannerUnlocked;
        IsOperational = true;
    }

    private void OnEnable() { if (survivors != null) survivors.SurvivorProcessed += ApplySurvivorDecision; }
    private void OnDisable() { if (survivors != null) survivors.SurvivorProcessed -= ApplySurvivorDecision; }

    public void AddResources(int funding = 0, int population = 0, int food = 0, int medicine = 0)
    {
        if (!IsOperational || funding < 0 || population < 0 || food < 0 || medicine < 0)
            return;

        Funding = AddClamped(Funding, funding);
        Population = AddClamped(Population, population);
        Food = AddClamped(Food, food);
        Medicine = AddClamped(Medicine, medicine);
        ResourcesChanged?.Invoke();
    }

    public bool TrySpendFunding(int amount)
    {
        if (!IsOperational || amount < 0 || Funding < amount)
            return false;

        Funding -= amount;
        ResourcesChanged?.Invoke();
        return true;
    }

    public bool TryConsumeSupplies(int food, int medicine)
    {
        if (!IsOperational || food < 0 || medicine < 0 || Food < food || Medicine < medicine)
            return false;

        Food -= food;
        Medicine -= medicine;
        ResourcesChanged?.Invoke();
        return true;
    }

    public bool TryTreatCamp(out string feedback) => TryPurchase(CampPurchase.Treatment, out feedback);
    public bool TryPurchaseResearch(out string feedback) => TryPurchase(CampPurchase.Research, out feedback);

    public (int Cost, int Reward) PurchaseTerms(CampPurchase purchase) => purchase switch
    {
        CampPurchase.Food => (foodCost, foodReward),
        CampPurchase.Medicine => (medicineCost, medicineReward),
        CampPurchase.Treatment => (treatmentCost, treatmentReward),
        CampPurchase.Research => (researchCost, researchReward),
        CampPurchase.Scanner => (scannerCost, 1),
        _ => (-1, 0)
    };

    public bool TryPurchase(CampPurchase purchase, out string feedback)
    {
        if (!IsOperational)
        {
            feedback = "Camp management is closed.";
            return false;
        }

        (int cost, int reward) = PurchaseTerms(purchase);
        if (cost < 0 || reward <= 0)
        {
            feedback = "This purchase is unavailable.";
            return false;
        }

        if (purchase == CampPurchase.Treatment && Stability >= 100 || purchase == CampPurchase.Research && Research >= 100)
        {
            feedback = purchase == CampPurchase.Treatment ? "Camp stability is already full." : "Vaccine research is complete.";
            return false;
        }

        if (purchase == CampPurchase.Scanner && ScannerUnlocked)
        {
            feedback = "Medical scanner is already owned.";
            return false;
        }

        int balance = purchase == CampPurchase.Treatment ? Medicine : Funding;
        if (balance < cost)
        {
            feedback = purchase == CampPurchase.Treatment ? "Not enough medicine." : "Not enough funding.";
            return false;
        }

        switch (purchase)
        {
            case CampPurchase.Food:
                Funding -= cost;
                Food = AddClamped(Food, reward);
                feedback = $"Received {reward} food.";
                break;
            case CampPurchase.Medicine:
                Funding -= cost;
                Medicine = AddClamped(Medicine, reward);
                feedback = $"Received {reward} medicine.";
                break;
            case CampPurchase.Treatment:
                Medicine -= cost;
                int restored = Mathf.Min(reward, 100 - Stability);
                Stability += restored;
                feedback = $"Restored {restored} stability.";
                break;
            case CampPurchase.Scanner:
                Funding -= cost;
                ScannerUnlocked = true;
                feedback = "Medical scanner purchased. Press 3 to equip it.";
                break;
            default:
                Funding -= cost;
                int progress = Mathf.Min(reward, 100 - Research);
                Research += progress;
                feedback = $"Vaccine research advanced by {progress}%.";
                break;
        }

        ResourcesChanged?.Invoke();
        return true;
    }

    internal int FeedResidents()
    {
        if (!IsOperational)
            return 0;

        int fed = Mathf.Min(Food, Population);
        int unfed = Population - fed;
        Food -= fed;
        Stability = (int)Math.Max(0L, Stability - 5L * unfed);
        ResourcesChanged?.Invoke();
        return unfed;
    }

    internal void Close() => IsOperational = false;

    private void ApplySurvivorDecision(SurvivorDecisionResult result)
    {
        if (!IsOperational)
            return;

        int fundingBefore = Funding;
        int stabilityBefore = Stability;
        bool admitted = result.Decision == SurvivorDecision.Admit;
        bool outbreak = admitted && result.Profile.IsInfected;
        LastDecisionCausedOutbreak = outbreak;
        if (result.IsCorrect)
        {
            Funding = AddClamped(Funding, 100);
            if (admitted)
                Population = AddClamped(Population, 1);
        }
        else
        {
            Funding = Mathf.Max(0, Funding - (outbreak ? 100 : 50));
            Stability = Mathf.Max(0, Stability - (outbreak ? 30 : 5));
        }

        if (survivorUI != null)
            survivorUI.AppendCampImpact(Funding - fundingBefore, Stability - stabilityBefore, outbreak);

        ResourcesChanged?.Invoke();
    }

    private static int AddClamped(int balance, int amount) => (int)Math.Min(int.MaxValue, (long)balance + amount);
}
