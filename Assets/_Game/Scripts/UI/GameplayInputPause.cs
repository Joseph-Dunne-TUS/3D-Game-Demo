using UnityEngine;

// Each modal captures the controls it found and restores them only while the campaign is active.
internal sealed class GameplayInputPause
{
    private bool movement;
    private bool look;
    private bool interactions;
    private bool locked;
    private bool hudVisible;

    public void Suspend(PlayerController player, PlayerInteraction interaction, GameObject hud)
    {
        movement = player.MovementInputEnabled;
        look = player.CameraInputEnabled;
        interactions = interaction.InteractionEnabled;
        locked = Cursor.lockState == CursorLockMode.Locked;
        hudVisible = hud.activeSelf;
        player.SetMovementInputEnabled(false);
        player.SetCameraInputEnabled(false);
        interaction.SetInteractionEnabled(false);
        player.SetCursorCaptured(false);
        hud.SetActive(false);
    }

    public void Resume(PlayerController player, PlayerInteraction interaction, GameObject hud, bool captureCursor)
    {
        hud.SetActive(hudVisible);
        player.SetMovementInputEnabled(movement);
        player.SetCameraInputEnabled(look);
        interaction.SetInteractionEnabled(interactions);
        player.SetCursorCaptured(captureCursor || locked);
    }
}
