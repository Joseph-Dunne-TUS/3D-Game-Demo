using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class PlayerEquipment : MonoBehaviour
{
    [SerializeField] private CampManager camp = null;
    [SerializeField] private GameManager game = null;
    [SerializeField] private SurvivorManager survivors = null;
    [SerializeField] private PlayerController player = null;
    [SerializeField] private PlayerInteraction interaction = null;
    [SerializeField] private MedicalScanner scanner = null;
    [SerializeField] private MedicalScannerUI scannerUI = null;
    [SerializeField] private InputActionReference toggleScanner = null;
    [SerializeField] private InputActionReference scan = null;

    private InputAction toggleAction;
    private InputAction scanAction;
    private SurvivorNPC displayedSurvivor;
    private bool visible;
    private bool displayedOwnership;
    private bool displayedEquipped;
    private bool scanRequested;
    private bool sawPressedState;
    private readonly HashSet<ButtonControl> heldScanButtons = new HashSet<ButtonControl>();

    public bool IsScannerEquipped { get; private set; }
    public event Action<bool> ScannerToggled;

    private void OnEnable()
    {
        toggleAction = CopyAction(toggleScanner);
        scanAction = scan != null ? scan.action : null;
        if (scanAction != null)
            InputSystem.onEvent += OnScanInput;
    }

    private void OnDisable()
    {
        toggleAction?.Dispose();
        if (scanAction != null)
            InputSystem.onEvent -= OnScanInput;
        toggleAction = scanAction = null;
        heldScanButtons.Clear();
        scanRequested = false;
        sawPressedState = false;
        visible = false;
        if (scanner != null) scanner.SetVisible(false);
        if (scannerUI != null) scannerUI.Hide();
    }

    private void LateUpdate()
    {
        bool pressedScan = scanRequested;
        scanRequested = false;
        // A cursor or Editor focus change can swallow the release event.
        if (!sawPressedState && heldScanButtons.Count > 0)
            heldScanButtons.RemoveWhere(button => !button.isPressed);
        sawPressedState = false;

        bool canUseEquipment = game.IsActive && interaction.GameplayInputEnabled;
        if (!canUseEquipment)
        {
            if (visible)
            {
                visible = false;
                scanner.SetVisible(false);
                scannerUI.Hide();
            }
            return;
        }

        bool owned = camp.ScannerUnlocked;
        bool inputWasAlreadyActive = visible && !player.CursorChangedThisFrame;
        SurvivorNPC active = survivors.ActiveSurvivor;
        if (owned && !player.CursorChangedThisFrame && toggleAction?.WasPressedThisFrame() == true)
        {
            IsScannerEquipped = !IsScannerEquipped;
            heldScanButtons.Clear();
            ScannerToggled?.Invoke(IsScannerEquipped);
        }

        if (!visible || displayedOwnership != owned || displayedEquipped != IsScannerEquipped || !ReferenceEquals(displayedSurvivor, active))
        {
            visible = true;
            displayedOwnership = owned;
            displayedEquipped = IsScannerEquipped;
            displayedSurvivor = active;
            scanner.SetVisible(IsScannerEquipped && owned, easeOut: visible && owned);
            scannerUI.Show(owned, IsScannerEquipped, active != null ? active.MeasuredTemperature : null);
        }

        if (owned && IsScannerEquipped && inputWasAlreadyActive && pressedScan &&
            scanner.TryScan(interaction, active, out bool foundTarget))
        {
            if (foundTarget)
                scannerUI.Show(true, true, active.MeasuredTemperature);
            else
                scannerUI.ShowNoTarget();
        }
    }

    private void OnScanInput(InputEventPtr inputEvent, InputDevice device)
    {
        if (!IsScannerEquipped || !inputEvent.IsA<StateEvent>() && !inputEvent.IsA<DeltaStateEvent>())
            return;

        // Read the configured button before the Editor or UI routes the shared mouse click.
        foreach (InputControl control in scanAction.controls)
        {
            if (control.device != device || control is not ButtonControl button || !button.ReadValueFromEvent(inputEvent, out float value))
                continue;

            if (value >= button.pressPointOrDefault)
            {
                sawPressedState = true;
                scanRequested |= heldScanButtons.Add(button);
            }
            else
                heldScanButtons.Remove(button);
        }
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            heldScanButtons.Clear();
            scanRequested = false;
        }
    }

    private static InputAction CopyAction(InputActionReference reference)
    {
        InputAction action = reference != null ? reference.action?.Clone() : null;
        action?.Enable();
        return action;
    }
}
