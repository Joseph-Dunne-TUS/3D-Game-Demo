using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CampManagementUI : MonoBehaviour
{
    [SerializeField] private CampManager camp = null;
    [SerializeField] private DayManager days = null;
    [SerializeField] private GameManager game = null;
    [SerializeField] private PlayerController player = null;
    [SerializeField] private PlayerInteraction interaction = null;
    [SerializeField] private GameObject panel = null;
    [SerializeField] private TMP_Text resources = null;
    [SerializeField] private TMP_Text feedback = null;
    [SerializeField] private TMP_Text shiftStatus = null;
    [SerializeField] private TMP_Text scannerStatus = null;
    [SerializeField] private Button scanner = null;
    [SerializeField] private Button food = null;
    [SerializeField] private Button medicine = null;
    [SerializeField] private Button treatment = null;
    [SerializeField] private Button research = null;
    [SerializeField] private Button endShift = null;
    [SerializeField] private GameObject interactionHud = null;

    private bool previousMovement;
    private bool previousLook;
    private bool previousInteraction;
    private bool previousCursorLock;
    private bool previousHudVisible;

    public bool IsOpen => panel != null && panel.activeSelf;
    public bool CanOpen => !IsOpen && game.IsActive && camp.IsOperational;
    public event Action VisibilityChanged;

    private void OnEnable()
    {
        camp.ResourcesChanged += Refresh;
        days.DayChanged += Refresh;
    }

    private void OnDisable()
    {
        camp.ResourcesChanged -= Refresh;
        days.DayChanged -= Refresh;
    }

    private void Start()
    {
        SetPurchaseLabel(food, CampPurchase.Food, "Buy food", "funding", " food");
        SetPurchaseLabel(medicine, CampPurchase.Medicine, "Buy medicine", "funding", " medicine");
        SetPurchaseLabel(treatment, CampPurchase.Treatment, "Treat camp", "medicine", " stability");
        SetPurchaseLabel(research, CampPurchase.Research, "Research vaccine", "funding", "%");
    }

    public void Open()
    {
        if (!CanOpen)
            return;

        previousMovement = player.MovementInputEnabled;
        previousLook = player.CameraInputEnabled;
        previousInteraction = interaction.InteractionEnabled;
        previousCursorLock = Cursor.lockState == CursorLockMode.Locked;
        previousHudVisible = interactionHud.activeSelf;
        player.SetMovementInputEnabled(false);
        player.SetCameraInputEnabled(false);
        interaction.SetInteractionEnabled(false);
        player.SetCursorCaptured(false);
        interactionHud.SetActive(false);
        feedback.text = string.Empty;
        panel.SetActive(true);
        Refresh();
        VisibilityChanged?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        panel.SetActive(false);
        if (game.IsActive)
        {
            interactionHud.SetActive(previousHudVisible);
            player.SetMovementInputEnabled(previousMovement);
            player.SetCameraInputEnabled(previousLook);
            interaction.SetInteractionEnabled(previousInteraction);
            player.SetCursorCaptured(previousCursorLock);
        }

        VisibilityChanged?.Invoke();
    }

    public void BuyFood() => Buy(CampPurchase.Food);
    public void BuyMedicine() => Buy(CampPurchase.Medicine);
    public void TreatCamp() => Buy(CampPurchase.Treatment);
    public void FundResearch() => Buy(CampPurchase.Research);
    public void BuyScanner() => Buy(CampPurchase.Scanner);

    public void EndShift()
    {
        if (IsOpen && !days.TryEndShift())
            feedback.text = "Finish today's inspections before ending the shift.";
    }

    private void LateUpdate()
    {
        if (IsOpen && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            Close();
    }

    private void Buy(CampPurchase purchase)
    {
        if (!IsOpen || !game.IsActive)
            return;

        camp.TryPurchase(purchase, out string message);
        feedback.text = message;
    }

    private void Refresh()
    {
        if (!IsOpen)
            return;

        resources.text = $"Day {days.CurrentDay} · {days.TimeOfDay}\nFunding  {camp.Funding}\nPopulation  {camp.Population}\nFood  {camp.Food}\nMedicine  {camp.Medicine}\nStability  {camp.Stability}%\nVaccine research  {camp.Research}%";
        treatment.interactable = camp.Stability < 100;
        research.interactable = camp.Research < 100;
        scannerStatus.text = camp.ScannerUnlocked ? "Medical scanner · Owned" : $"Buy medical scanner · {camp.ScannerCost} funding";
        if (scanner != null)
            scanner.interactable = !camp.ScannerUnlocked;

        endShift.interactable = days.CanEndShift;
        int unfed = Mathf.Max(0, camp.Population - camp.Food);
        shiftStatus.text = !days.IsBatchComplete ? "Finish today's inspections to end the shift."
            : unfed > 0 ? $"Meal shortage · {unfed} unfed at 5 stability each."
            : $"Shift meal costs {camp.Population} food.";
        if (days.ShouldRecommendScanner)
            shiftStatus.text += "\nRecommended for Day 3: buy the scanner.";
    }

    private void SetPurchaseLabel(Button button, CampPurchase purchase, string title, string currency, string rewardSuffix)
    {
        (int cost, int reward) = camp.PurchaseTerms(purchase);
        button.GetComponentInChildren<TMP_Text>(true).text = $"{title} · {cost} {currency} / +{reward}{rewardSuffix}";
    }
}
