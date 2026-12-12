using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SupplyCrate : MonoBehaviour, IInteractable
{
    [SerializeField] private string supplyName = "Supplies";
    [SerializeField, Min(0)] private int funding = 0;
    [SerializeField, Min(0)] private int food = 0;
    [SerializeField, Min(0)] private int medicine = 0;
    [SerializeField] private CampManager camp = null;
    [SerializeField] private GameManager game = null;
    [SerializeField] private PlayerHealthUI hud = null;

    private bool collected;
    private string prompt;

    public string InteractionPrompt => prompt;
    public event Action Collected;

    private void Awake() => prompt = $"[E] Collect {supplyName}";

    public bool CanInteract(PlayerInteraction player) =>
        isActiveAndEnabled && !collected && player != null && player.GameplayInputEnabled &&
        game != null && game.IsActive && camp != null && camp.IsOperational &&
        funding >= 0 && food >= 0 && medicine >= 0 && (funding > 0 || food > 0 || medicine > 0);

    public void Interact(PlayerInteraction player)
    {
        if (!CanInteract(player))
            return;

        collected = true;
        camp.AddResources(funding: funding, food: food, medicine: medicine);
        if (hud != null)
        {
            var rewards = new List<string>(3);
            if (funding > 0) rewards.Add($"+{funding} funding");
            if (food > 0) rewards.Add($"+{food} food");
            if (medicine > 0) rewards.Add($"+{medicine} medicine");
            hud.ShowFeedback(string.Join(" · ", rewards));
        }

        gameObject.SetActive(false);
        Collected?.Invoke();
    }
}
