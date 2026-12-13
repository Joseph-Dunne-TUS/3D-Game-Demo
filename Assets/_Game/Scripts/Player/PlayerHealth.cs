using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[DefaultExecutionOrder(110)]
public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maximumHealth = 100;
    [SerializeField, Min(1)] private int healingAmount = 30;
    [SerializeField, Min(1)] private int medicineCost = 1;
    [SerializeField] private GameManager game = null;
    [SerializeField] private CampManager camp = null;
    [SerializeField] private CampSafeZone safeZone = null;
    [SerializeField] private PlayerInteraction interaction = null;
    [SerializeField] private InputActionReference heal = null;

    private InputAction healAction;

    public int CurrentHealth { get; private set; }
    public int MaximumHealth => Mathf.Max(1, maximumHealth);
    public bool IsAlive => CurrentHealth > 0;
    public bool IsProtected => safeZone != null && safeZone.Contains(transform.position);
    public bool GameplayInputEnabled => IsOperational && interaction != null && interaction.GameplayInputEnabled;
    public event Action<int, int> HealthChanged;
    public event Action Died;
    public event Action MedicineUsed;
    public event Action<string> Feedback;

    private bool IsOperational => isActiveAndEnabled && game != null && game.IsActive && IsAlive;

    private void Awake() => CurrentHealth = MaximumHealth;

    private void OnEnable()
    {
        healAction = heal != null ? heal.action?.Clone() : null;
        healAction?.Enable();
    }

    private void OnDisable()
    {
        healAction?.Dispose();
        healAction = null;
    }

    private void LateUpdate()
    {
        if (healAction?.WasPressedThisFrame() == true)
            TryUseMedicine();
    }

    public bool TakeDamage(int amount)
    {
        if (!IsOperational || amount <= 0)
            return false;

        SetHealth(Mathf.Max(0, CurrentHealth - amount));
        if (!IsAlive)
            Died?.Invoke();
        return true;
    }

    public bool Heal(int amount)
    {
        if (!IsOperational || amount <= 0 || CurrentHealth >= MaximumHealth)
            return false;

        SetHealth(CurrentHealth + Mathf.Min(amount, MaximumHealth - CurrentHealth));
        return true;
    }

    public bool TryUseMedicine()
    {
        if (!GameplayInputEnabled || camp == null || !IsProtected || CurrentHealth >= MaximumHealth)
            return false;

        if (!camp.TryConsumeSupplies(0, Mathf.Max(1, medicineCost)))
        {
            Feedback?.Invoke("Not enough camp medicine.");
            return false;
        }

        int restored = Mathf.Min(Mathf.Max(1, healingAmount), MaximumHealth - CurrentHealth);
        Heal(restored);
        MedicineUsed?.Invoke();
        Feedback?.Invoke($"Used camp medicine · +{restored} health");
        return true;
    }

    private void SetHealth(int value)
    {
        int previous = CurrentHealth;
        CurrentHealth = value;
        HealthChanged?.Invoke(previous, value);
    }
}
