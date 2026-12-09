using UnityEngine;

[DisallowMultipleComponent]
public sealed class TestInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "[E] Interact";
    [SerializeField] private bool available = true;
    [SerializeField] private Renderer targetRenderer = null;
    [SerializeField] private Color activeColor = new Color(0.24f, 0.8f, 0.45f);

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    private MaterialPropertyBlock properties;
    private int colorProperty = -1;
    private Color originalColor;
    private bool isOn;

    public string InteractionPrompt => prompt;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        Material material = targetRenderer != null ? targetRenderer.sharedMaterial : null;
        if (material == null)
            return;

        if (material.HasProperty(BaseColor))
            colorProperty = BaseColor;
        else if (material.HasProperty(ColorProperty))
            colorProperty = ColorProperty;

        if (colorProperty == -1)
            return;

        properties = new MaterialPropertyBlock();
        targetRenderer.GetPropertyBlock(properties);
        originalColor = properties.HasColor(colorProperty) ? properties.GetColor(colorProperty) : material.GetColor(colorProperty);
    }

    public bool CanInteract(PlayerInteraction player) => isActiveAndEnabled && available;

    public void Interact(PlayerInteraction player)
    {
        if (!CanInteract(player))
            return;

        isOn = !isOn;
        if (properties != null && targetRenderer != null)
        {
            targetRenderer.GetPropertyBlock(properties);
            properties.SetColor(colorProperty, isOn ? activeColor : originalColor);
            targetRenderer.SetPropertyBlock(properties);
        }

        Debug.Log($"{name} interaction test switched {(isOn ? "on" : "off")}.", this);
    }
}
