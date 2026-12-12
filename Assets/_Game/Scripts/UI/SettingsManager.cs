using UnityEngine;
using System;

internal static class SettingsManager
{
    private const string Prefix = "BorderIsolation.Settings.";
    private static Vector2Int defaultResolution;
    private static bool defaultFullscreen;
    private static bool defaultVSync;

    public static event Action ControlsChanged;
    public static int Volume { get; private set; }
    public static int Sensitivity { get; private set; }
    public static float MouseMultiplier => Sensitivity / 100f;
    public static int? FieldOfView { get; private set; }
    public static Vector2Int Resolution { get; private set; }
    public static bool Fullscreen { get; private set; }
    public static bool VSync { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSubscriptions() => ControlsChanged = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        defaultResolution = new Vector2Int(Screen.width, Screen.height);
        defaultFullscreen = Screen.fullScreen;
        defaultVSync = QualitySettings.vSyncCount > 0;
        Volume = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Volume", 100), 0, 100);
        Sensitivity = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Sensitivity", 100), 25, 250);
        FieldOfView = PlayerPrefs.HasKey(Prefix + "FieldOfView")
            ? Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "FieldOfView"), 60, 100) : null;
        Resolution = new Vector2Int(
            Mathf.Max(1, PlayerPrefs.GetInt(Prefix + "Width", defaultResolution.x)),
            Mathf.Max(1, PlayerPrefs.GetInt(Prefix + "Height", defaultResolution.y)));
        Fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", defaultFullscreen ? 1 : 0) != 0;
        VSync = PlayerPrefs.GetInt(Prefix + "VSync", defaultVSync ? 1 : 0) != 0;
        AudioListener.volume = Volume / 100f;
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        if (PlayerPrefs.HasKey(Prefix + "Width") || PlayerPrefs.HasKey(Prefix + "Fullscreen"))
            ApplyDisplay();
    }

    public static void SetVolume(float value)
    {
        Volume = Mathf.Clamp(Mathf.RoundToInt(value), 0, 100);
        AudioListener.volume = Volume / 100f;
        PlayerPrefs.SetInt(Prefix + "Volume", Volume);
    }

    public static void SetSensitivity(float value)
    {
        Sensitivity = Mathf.Clamp(Mathf.RoundToInt(value), 25, 250);
        PlayerPrefs.SetInt(Prefix + "Sensitivity", Sensitivity);
        ControlsChanged?.Invoke();
    }

    public static void SetFieldOfView(float value)
    {
        int angle = Mathf.Clamp(Mathf.RoundToInt(value), 60, 100);
        FieldOfView = angle;
        PlayerPrefs.SetInt(Prefix + "FieldOfView", angle);
        ControlsChanged?.Invoke();
    }

    public static void SetResolution(Vector2Int size)
    {
        if (size.x <= 0 || size.y <= 0)
            return;

        Resolution = size;
        PlayerPrefs.SetInt(Prefix + "Width", size.x);
        PlayerPrefs.SetInt(Prefix + "Height", size.y);
        ApplyDisplay();
    }

    public static void SetFullscreen(bool value)
    {
        Fullscreen = value;
        PlayerPrefs.SetInt(Prefix + "Fullscreen", value ? 1 : 0);
        ApplyDisplay();
    }

    public static void SetVSync(bool value)
    {
        VSync = value;
        QualitySettings.vSyncCount = value ? 1 : 0;
        PlayerPrefs.SetInt(Prefix + "VSync", value ? 1 : 0);
    }

    public static void RestoreDefaults()
    {
        SetVolume(100);
        SetSensitivity(100);
        FieldOfView = null;
        PlayerPrefs.DeleteKey(Prefix + "FieldOfView");
        Resolution = defaultResolution;
        Fullscreen = defaultFullscreen;
        ApplyDisplay();
        PlayerPrefs.DeleteKey(Prefix + "Width");
        PlayerPrefs.DeleteKey(Prefix + "Height");
        PlayerPrefs.DeleteKey(Prefix + "Fullscreen");
        SetVSync(defaultVSync);
        ControlsChanged?.Invoke();
        PlayerPrefs.Save();
    }

    private static void ApplyDisplay()
    {
#if !UNITY_EDITOR
        Screen.SetResolution(Resolution.x, Resolution.y, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
    }
}
