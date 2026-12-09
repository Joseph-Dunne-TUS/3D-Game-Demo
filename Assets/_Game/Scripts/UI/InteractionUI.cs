using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class InteractionUI : MonoBehaviour
{
    [SerializeField] private TMP_Text promptText = null;

    private void Awake() => SetPrompt(null);

    public void SetPrompt(string prompt)
    {
        if (promptText == null)
            return;

        bool show = !string.IsNullOrEmpty(prompt);
        if (show && promptText.text != prompt)
            promptText.text = prompt;

        if (promptText.gameObject.activeSelf != show)
            promptText.gameObject.SetActive(show);
    }
}
