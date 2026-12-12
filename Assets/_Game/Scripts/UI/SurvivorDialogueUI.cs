using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SurvivorDialogueUI : MonoBehaviour
{
    [SerializeField] private TMP_Text survivorName = null;
    [SerializeField] private TMP_Text background = null;
    [SerializeField] private TMP_Text dialogue = null;

    internal void Present(SurvivorData profile)
    {
        if (profile != null)
        {
            survivorName.text = profile.DisplayName;
            background.text = profile.Background;
            dialogue.text = profile.Dialogue;
        }

        gameObject.SetActive(profile != null && !string.IsNullOrWhiteSpace(profile.Dialogue));
    }
}
