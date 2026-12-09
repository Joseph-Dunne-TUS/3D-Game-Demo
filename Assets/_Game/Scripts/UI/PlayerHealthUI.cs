using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PlayerHealthUI : MonoBehaviour
{
    [SerializeField] private PlayerHealth player = null;
    [SerializeField] private GameObject panel = null;
    [SerializeField] private TMP_Text health = null;
    [SerializeField] private TMP_Text healPrompt = null;
    [SerializeField] private TMP_Text feedback = null;
    [SerializeField] private Image fill = null;
    [SerializeField] private Image damageOverlay = null;

    private float damageTime;
    private float feedbackTime;
    private const float FlashDuration = 0.45f;

    private void OnEnable()
    {
        if (player == null)
            return;

        player.HealthChanged += UpdateHealth;
        player.Feedback += ShowFeedback;
    }

    private void Start()
    {
        if (player != null)
            UpdateHealth(player.CurrentHealth, player.CurrentHealth);
    }

    private void OnDisable()
    {
        if (player == null)
            return;

        player.HealthChanged -= UpdateHealth;
        player.Feedback -= ShowFeedback;
    }

    private void LateUpdate()
    {
        bool show = player != null && player.GameplayInputEnabled;
        panel.SetActive(show);
        if (!show)
        {
            damageTime = feedbackTime = 0f;
            damageOverlay.enabled = false;
            return;
        }

        healPrompt.enabled = player.IsProtected && player.CurrentHealth < player.MaximumHealth;
        feedback.enabled = Time.unscaledTime < feedbackTime;
        float strength = Mathf.Clamp01((damageTime - Time.unscaledTime) / FlashDuration);
        damageOverlay.enabled = strength > 0f;
        if (strength > 0f)
            damageOverlay.color = new Color(0.74f, 0.05f, 0.06f, strength * 0.20f);
    }

    public void ShowFeedback(string message)
    {
        feedback.text = message;
        feedbackTime = Time.unscaledTime + 2.4f;
    }

    private void UpdateHealth(int previous, int current)
    {
        health.text = $"Health  {current} / {player.MaximumHealth}";
        fill.fillAmount = (float)current / player.MaximumHealth;
        if (current >= previous)
            return;

        damageTime = Time.unscaledTime + FlashDuration;
        ShowFeedback($"−{previous - current} health");
    }
}
