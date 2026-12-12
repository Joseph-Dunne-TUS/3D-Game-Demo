using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class MenuBuildConfiguration
{
    internal const string MainMenu = "Assets/_Game/Scenes/MainMenu.unity";
    internal const string Campaign = "Assets/_Game/Scenes/BorderIsolation.unity";
    private static readonly string[] ScenePaths = { MainMenu, Campaign };

    internal static void Apply()
    {
        if (ScenePaths.Any(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null))
            throw new InvalidOperationException("Both Border Isolation scene assets must exist before configuring the build.");
        if (!EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).SequenceEqual(ScenePaths))
        {
            EditorBuildSettings.scenes = ScenePaths.Select(path => new EditorBuildSettingsScene(path, true))
                .Concat(EditorBuildSettings.scenes.Where(scene => !scene.enabled && !ScenePaths.Contains(scene.path))).ToArray();
        }
        if (PlayerSettings.productName != "Border Isolation") PlayerSettings.productName = "Border Isolation";
        if (PlayerSettings.bundleVersion != "0.1.0") PlayerSettings.bundleVersion = "0.1.0";
    }

    [MenuItem("Tools/Border Isolation/Build Windows Development Player")]
    private static void BuildWindows()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            Debug.LogWarning("Save open scenes and leave Play Mode before building.");
            return;
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            Debug.LogError("Windows Standalone Build Support is required for this Editor.");
            return;
        }

        string destination = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows", "Border Isolation.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = ScenePaths,
            locationPathName = destination,
            target = BuildTarget.StandaloneWindows64,
            subtarget = (int)StandaloneBuildSubtarget.Player,
            options = BuildOptions.Development,
        });
        if (report.summary.result == BuildResult.Succeeded)
            Debug.Log($"Windows development build saved to {destination}");
        else
            Debug.LogError($"Windows development build {report.summary.result} with {report.summary.totalErrors} errors.");
    }
}
