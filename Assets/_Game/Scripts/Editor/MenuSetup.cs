using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class MenuSetup
{
    [MenuItem("Tools/Border Isolation/Set Up Menus")]
    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            Debug.LogWarning("Save open scenes and leave Play Mode before setting up menus.");
            return;
        }

        Scene original = SceneManager.GetActiveScene();
        bool openedMain = false;
        bool openedGame = false;
        Scene main = default;
        Scene game = default;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set Up Menus");
        try
        {
            main = GetScene(MenuBuildConfiguration.MainMenu, out openedMain);
            game = GetScene(MenuBuildConfiguration.Campaign, out openedGame);
            var builder = new MenuCanvasBuilder(TMP_Settings.defaultFontAsset);
            SceneManager.SetActiveScene(main);
            ConfigureMain(main, builder);
            SceneManager.SetActiveScene(game);
            ConfigureGameplay(game, builder);
            Undo.FlushUndoRecordObjects();
            if (main.isDirty && !EditorSceneManager.SaveScene(main) || game.isDirty && !EditorSceneManager.SaveScene(game))
                throw new InvalidOperationException("Unity could not save the configured menu scenes.");
            MenuBuildConfiguration.Apply();
            Undo.CollapseUndoOperations(group);
            Debug.Log("Border Isolation menus and build scene list are configured.");
        }
        catch (Exception exception)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogError($"Menu setup stopped: {exception.Message}");
        }
        finally
        {
            if (original.IsValid() && original.isLoaded)
                SceneManager.SetActiveScene(original);
            if (openedGame && game.IsValid()) EditorSceneManager.CloseScene(game, true);
            if (openedMain && main.IsValid()) EditorSceneManager.CloseScene(main, true);
        }
    }

    private static Scene GetScene(string path, out bool opened)
    {
        Scene existing = SceneManager.GetSceneByPath(path);
        opened = !existing.isLoaded;
        return opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : existing;
    }

    private static void ConfigureMain(Scene scene, MenuCanvasBuilder builder)
    {
        if (Find<MainMenuUI>(scene) != null)
            return;

        Transform root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "===== UI =====")?.transform;
        if (root == null)
            root = MenuCanvasBuilder.New("===== UI =====", null).transform;
        if (root.Find("MainMenuCanvas") != null)
            throw new InvalidOperationException("An existing MainMenuCanvas needs its references checked before setup.");

        GameObject canvas = MenuCanvasBuilder.New("MainMenuCanvas", root, typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        if (Find<EventSystem>(scene) == null)
        {
            GameObject events = MenuCanvasBuilder.New("EventSystem", root, typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = events.GetComponent<InputSystemUIInputModule>();
            const string inputPath = "Assets/InputSystem_Actions.inputactions";
            module.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputPath);
            InputActionReference[] references = AssetDatabase.LoadAllAssetsAtPath(inputPath).OfType<InputActionReference>().ToArray();
            InputActionReference Input(string name) => references.FirstOrDefault(r => r.action?.actionMap?.name == "UI" && r.action.name == name)
                ?? throw new InvalidOperationException($"Missing UI input action: {name}");
            module.point = Input("Point");
            module.leftClick = Input("Click");
            module.rightClick = Input("RightClick");
            module.middleClick = Input("MiddleClick");
            module.scrollWheel = Input("ScrollWheel");
            module.move = Input("Navigate");
            module.submit = Input("Submit");
            module.cancel = Input("Cancel");
        }

        var controller = Undo.AddComponent<MainMenuUI>(canvas);
        GameObject home = builder.MainMenu(canvas.transform, controller);
        SettingsUI settings = builder.Settings(canvas.transform, controller.Back);
        GameObject controls = builder.Controls(canvas.transform, controller.Back);
        GameObject credits = builder.Credits(canvas.transform, controller.Back);
        Bind(controller, ("home", home), ("settings", settings), ("controls", controls), ("credits", credits));
    }

    private static void ConfigureGameplay(Scene scene, MenuCanvasBuilder builder)
    {
        if (Find<PauseMenuUI>(scene) != null)
            return;

        Transform canvas = scene.GetRootGameObjects().Single(go => go.name == "===== UI =====").transform.Find("GameplayCanvas");
        Transform hud = canvas?.Find("Interaction HUD");
        GameResultUI results = Find<GameResultUI>(scene);
        Transform report = results?.transform.Find("Game Result Panel/Shift Report");
        PlayerController player = Find<PlayerController>(scene);
        PlayerInteraction interaction = player?.GetComponent<PlayerInteraction>();
        GameManager game = Find<GameManager>(scene);
        CampManagementUI terminal = Find<CampManagementUI>(scene);
        NarrativeManager narrative = Find<NarrativeManager>(scene);
        if (canvas == null || hud == null || report == null || player == null || interaction == null ||
            game == null || terminal == null || narrative == null || Find<EventSystem>(scene) == null)
            throw new InvalidOperationException("The existing gameplay canvas, player, systems, report and EventSystem are required.");
        if (new[] { "Pause Menu", "Settings Panel", "How To Play Panel", "Confirmation Panel", "Pause Menu Controller" }
            .Any(name => canvas.Find(name) != null))
            throw new InvalidOperationException("A gameplay menu already exists. Existing objects were preserved.");

        var pause = Undo.AddComponent<PauseMenuUI>(MenuCanvasBuilder.New("Pause Menu Controller", canvas));
        GameObject menu = builder.Pause(canvas, pause);
        SettingsUI settings = builder.Settings(canvas, pause.Back);
        GameObject controls = builder.Controls(canvas, pause.Back);
        GameObject confirmation = builder.Confirmation(canvas, pause);
        Bind(pause, ("player", player), ("interaction", interaction), ("game", game), ("terminal", terminal),
            ("narrative", narrative), ("interactionHud", hud.gameObject), ("menu", menu), ("settings", settings),
            ("controls", controls), ("confirmation", confirmation));
        if (report.Find("Main Menu") == null)
            builder.Button(report, "Main Menu", new Vector2(252, -548), new Vector2(200, 49), results.MainMenu);
    }

    private static T Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .Select(root => root.GetComponentInChildren<T>(true)).FirstOrDefault(component => component != null);

    internal static void Bind(UnityEngine.Object target, params (string Field, UnityEngine.Object Value)[] references) =>
        CampManagementSetup.Bind(target, references);
}
