using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SettingsUI : MonoBehaviour
{
    [SerializeField] private Slider volume = null;
    [SerializeField] private Slider sensitivity = null;
    [SerializeField] private Slider fieldOfView = null;
    [SerializeField] private TMP_Text volumeValue = null;
    [SerializeField] private TMP_Text sensitivityValue = null;
    [SerializeField] private TMP_Text fieldOfViewValue = null;
    [SerializeField] private TMP_Dropdown resolution = null;
    [SerializeField] private Toggle fullscreen = null;
    [SerializeField] private Toggle vSync = null;

    private readonly List<Vector2Int> sizes = new();

    private void OnEnable()
    {
        Refresh();
        volume.onValueChanged.AddListener(ChangeVolume);
        sensitivity.onValueChanged.AddListener(ChangeSensitivity);
        fieldOfView.onValueChanged.AddListener(ChangeFieldOfView);
        resolution.onValueChanged.AddListener(ChangeResolution);
        fullscreen.onValueChanged.AddListener(SettingsManager.SetFullscreen);
        vSync.onValueChanged.AddListener(SettingsManager.SetVSync);
    }

    private void OnDisable()
    {
        if (volume != null) volume.onValueChanged.RemoveListener(ChangeVolume);
        if (sensitivity != null) sensitivity.onValueChanged.RemoveListener(ChangeSensitivity);
        if (fieldOfView != null) fieldOfView.onValueChanged.RemoveListener(ChangeFieldOfView);
        if (resolution != null) resolution.onValueChanged.RemoveListener(ChangeResolution);
        if (fullscreen != null) fullscreen.onValueChanged.RemoveListener(SettingsManager.SetFullscreen);
        if (vSync != null) vSync.onValueChanged.RemoveListener(SettingsManager.SetVSync);
        PlayerPrefs.Save();
    }

    public void RestoreDefaults()
    {
        SettingsManager.RestoreDefaults();
        Refresh();
    }

    private void Refresh()
    {
        volume.SetValueWithoutNotify(SettingsManager.Volume);
        sensitivity.SetValueWithoutNotify(SettingsManager.Sensitivity);
        fieldOfView.SetValueWithoutNotify(SettingsManager.FieldOfView ?? 60);
        fullscreen.SetIsOnWithoutNotify(SettingsManager.Fullscreen);
        vSync.SetIsOnWithoutNotify(SettingsManager.VSync);
        RefreshValues();

        sizes.Clear();
        foreach (Resolution mode in Screen.resolutions)
            AddSize(new Vector2Int(mode.width, mode.height));
        AddSize(SettingsManager.Resolution);
        AddSize(new Vector2Int(Screen.width, Screen.height));
        sizes.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
        resolution.ClearOptions();
        resolution.AddOptions(sizes.ConvertAll(size => $"{size.x} × {size.y}"));
        resolution.SetValueWithoutNotify(Mathf.Max(0, sizes.IndexOf(SettingsManager.Resolution)));
        resolution.RefreshShownValue();
    }

    private void AddSize(Vector2Int size)
    {
        if (size.x > 0 && size.y > 0 && !sizes.Contains(size))
            sizes.Add(size);
    }

    private void ChangeVolume(float value) { SettingsManager.SetVolume(value); RefreshValues(); }
    private void ChangeSensitivity(float value) { SettingsManager.SetSensitivity(value); RefreshValues(); }
    private void ChangeFieldOfView(float value) { SettingsManager.SetFieldOfView(value); RefreshValues(); }
    private void ChangeResolution(int index) => SettingsManager.SetResolution(sizes[index]);

    private void RefreshValues()
    {
        volumeValue.text = $"{SettingsManager.Volume}%";
        sensitivityValue.text = $"{SettingsManager.Sensitivity}%";
        fieldOfViewValue.text = $"{SettingsManager.FieldOfView ?? 60}°";
    }
}
