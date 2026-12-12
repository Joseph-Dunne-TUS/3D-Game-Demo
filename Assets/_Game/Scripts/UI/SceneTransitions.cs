using UnityEngine;
using UnityEngine.SceneManagement;

internal static class SceneTransitions
{
    public const string MainMenu = "Assets/_Game/Scenes/MainMenu.unity";
    public const string Campaign = "Assets/_Game/Scenes/BorderIsolation.unity";
    public static bool IsLoading { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => IsLoading = false;

    public static void Load(string scenePath)
    {
        if (IsLoading)
            return;

        int buildIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);
        if (buildIndex < 0)
        {
            Debug.LogError($"The scene is unavailable in the build scene list: {scenePath}");
            return;
        }

        IsLoading = true;
        ResetPresentation();
        SceneManager.LoadSceneAsync(buildIndex).completed += _ => IsLoading = false;
    }

    public static void Quit()
    {
        if (IsLoading)
            return;

        IsLoading = true;
        ResetPresentation();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void ResetPresentation()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
