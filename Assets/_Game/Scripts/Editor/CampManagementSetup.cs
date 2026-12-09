using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class CampManagementSetup
{
    private const string ScenePath = "Assets/_Game/Scenes/BorderIsolation.unity";
    private const string InputPath = "Assets/InputSystem_Actions.inputactions";
    private const string UndoName = "Set Up Camp Management";

    [MenuItem("Tools/Border Isolation/Set Up Camp Management")]
    private static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
        {
            Debug.LogWarning("Open the saved BorderIsolation scene in Edit Mode before running camp setup.");
            return;
        }

        try { Configure(scene); }
        catch (Exception exception) { Debug.LogError($"Camp setup stopped: {exception.Message}"); }
    }

    private static void Configure(Scene scene)
    {
        Transform systems = Root(scene, "===== SYSTEMS =====");
        if (systems.Find("GameManager")?.GetComponent<GameManager>() != null)
        {
            Debug.Log("Camp management is already configured. Existing scene objects and values were preserved.");
            return;
        }

        Transform environment = Root(scene, "===== ENVIRONMENT =====");
        Transform ui = Root(scene, "===== UI =====");
        Transform canvas = ui.Find("GameplayCanvas");
        Transform office = environment.Find("RefugeeCamp/Guard Office");
        Transform checkpoint = environment.Find("Checkpoint");
        Transform computer = office?.Find("Computer Terminal");
        Light sun = environment.Find("Directional Light")?.GetComponent<Light>();
        Volume volume = environment.Find("Global Volume")?.GetComponent<Volume>();
        TestInteractable placeholder = computer?.GetComponent<TestInteractable>();
        SurvivorManager survivors = systems.Find("SurvivorManager")?.GetComponent<SurvivorManager>();
        PlayerController player = Root(scene, "===== PLAYER =====").Find("Player")?.GetComponent<PlayerController>();
        PlayerInteraction interaction = player?.GetComponent<PlayerInteraction>();
        SurvivorInspectionUI survivorUI = canvas?.GetComponentInChildren<SurvivorInspectionUI>(true);
        Transform interactionHud = canvas?.Find("Interaction HUD");
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (canvas == null || placeholder == null || sun == null || volume == null || survivors == null ||
            player == null || interaction == null || survivorUI == null || interactionHud == null || font == null)
            throw new InvalidOperationException("The configured player, guard-office terminal, checkpoint HUD, light, Global Volume and TMP resources are required.");

        if (systems.Find("CampManager") != null || systems.Find("DayManager") != null || systems.Find("DayNightController") != null ||
            canvas.Find("Camp HUD") != null || canvas.Find("Camp Management") != null || canvas.Find("Game Result") != null ||
            office.Find("Guard Office Lamp") != null || checkpoint.Find("Inspection Lamp") != null ||
            computer.GetComponents<MonoBehaviour>().Any(item => item is IInteractable && item != placeholder))
            throw new InvalidOperationException("An existing object uses one of the setup names. The existing configuration was preserved.");

        EventSystem eventSystem = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<EventSystem>(true)).SingleOrDefault();
        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        InputActionReference[] uiActions = AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>().ToArray();
        if (actions == null || !new[] { "Point", "Click", "Navigate", "Submit", "Cancel" }.All(name => FindUIAction(uiActions, name) != null))
            throw new InvalidOperationException("The existing UI input map is required.");

        SurvivorData[] profiles = Enumerable.Range(1, 6).Select(number => AssetDatabase.LoadAssetAtPath<SurvivorData>(
            $"Assets/_Game/ScriptableObjects/Survivors/Survivor_{number:00}.asset")).ToArray();
        if (profiles.Any(profile => profile == null))
            throw new InvalidOperationException("The six existing survivor profiles are required.");

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        try
        {
            CampManager camp = Add<CampManager>("CampManager", systems);
            DayManager days = Add<DayManager>("DayManager", systems);
            GameManager game = Add<GameManager>("GameManager", systems);
            DayNightController lighting = Add<DayNightController>("DayNightController", systems);
            CampManagementUI terminal = CampManagementCanvas.BuildTerminal(canvas, font, camp, days, game, player, interaction, interactionHud.gameObject);
            GameResultUI results = CampManagementCanvas.BuildResults(canvas, font);
            CampManagementCanvas.BuildHud(canvas, font, camp, days, game, terminal);
            ConfigureInput(canvas.gameObject, ui, eventSystem, actions, uiActions);
            ResizeSurvivorFeedback(survivorUI);

            Bind(camp, ("survivors", survivors), ("survivorUI", survivorUI));
            Bind(game, ("camp", camp), ("days", days), ("survivors", survivors), ("player", player),
                ("interaction", interaction), ("terminal", terminal), ("results", results));
            Bind(days, ("survivors", survivors), ("game", game), ("lighting", lighting), ("terminal", terminal));
            ConfigureDays(days, profiles);

            Bind(lighting, ("directionalLight", sun), ("globalVolume", volume));
            SerializedObject lights = new SerializedObject(lighting);
            SerializedProperty campLights = lights.FindProperty("campLights");
            campLights.arraySize = 2;
            Renderer monitor = computer.Find("Monitor")?.GetComponent<Renderer>();
            Vector3 terminalPosition = monitor != null ? monitor.bounds.center : computer.position;
            campLights.GetArrayElementAtIndex(0).objectReferenceValue = CreateLamp(office, "Guard Office Lamp", terminalPosition + new Vector3(0, 1.2f, 1.1f), 12, 9);
            Transform inspection = checkpoint.Find("InspectionPoint");
            campLights.GetArrayElementAtIndex(1).objectReferenceValue = CreateLamp(checkpoint, "Inspection Lamp", inspection.position + new Vector3(1.7f, 3.8f, 0), 16, 11);
            lights.ApplyModifiedProperties();

            SerializedObject survivorSettings = new SerializedObject(survivors);
            survivorSettings.FindProperty("startBatchAutomatically").boolValue = false;
            survivorSettings.ApplyModifiedProperties();
            CampTerminal campTerminal = Undo.AddComponent<CampTerminal>(computer.gameObject);
            Bind(campTerminal, ("management", terminal));
            Undo.DestroyObjectImmediate(placeholder);

            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save the configured scene.");

            Undo.CollapseUndoOperations(group);
            Debug.Log("Camp management, two daily shifts, lighting and game results are configured.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static void ConfigureDays(DayManager days, SurvivorData[] profiles)
    {
        SerializedObject values = new SerializedObject(days);
        SerializedProperty schedule = values.FindProperty("dailyBatches");
        schedule.arraySize = 2;
        for (int day = 0; day < 2; day++)
        {
            SerializedProperty batch = schedule.GetArrayElementAtIndex(day).FindPropertyRelative("profiles");
            batch.arraySize = 3;
            for (int i = 0; i < 3; i++)
                batch.GetArrayElementAtIndex(i).objectReferenceValue = profiles[day * 3 + i];
        }

        values.ApplyModifiedProperties();
    }

    private static void ResizeSurvivorFeedback(SurvivorInspectionUI survivorUI)
    {
        SerializedObject values = new SerializedObject(survivorUI);
        if (values.FindProperty("feedback").objectReferenceValue is TMP_Text feedback &&
            values.FindProperty("batchComplete").objectReferenceValue is TMP_Text complete)
        {
            Undo.RecordObject(feedback.rectTransform, UndoName);
            Undo.RecordObject(complete.rectTransform, UndoName);
            feedback.rectTransform.sizeDelta = new Vector2(720, 72);
            complete.rectTransform.anchoredPosition = new Vector2(0, feedback.rectTransform.anchoredPosition.y - 74);
        }
    }

    private static void ConfigureInput(GameObject canvas, Transform ui, EventSystem eventSystem, InputActionAsset actions, InputActionReference[] references)
    {
        if (!canvas.TryGetComponent(out GraphicRaycaster _))
            Undo.AddComponent<GraphicRaycaster>(canvas);
        if (eventSystem == null)
            eventSystem = Add<EventSystem>("EventSystem", ui);

        if (!eventSystem.TryGetComponent(out InputSystemUIInputModule module))
            module = Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);

        foreach (BaseInputModule other in eventSystem.GetComponents<BaseInputModule>())
        {
            if (other != module && other.enabled)
            {
                Undo.RecordObject(other, UndoName);
                other.enabled = false;
            }
        }

        Undo.RecordObject(module, UndoName);
        if (module.actionsAsset == null || module.point == null || module.leftClick == null || module.actionsAsset != actions)
        {
            module.actionsAsset = actions;
            module.point = FindUIAction(references, "Point");
            module.leftClick = FindUIAction(references, "Click");
            module.rightClick = FindUIAction(references, "RightClick");
            module.middleClick = FindUIAction(references, "MiddleClick");
            module.scrollWheel = FindUIAction(references, "ScrollWheel");
            module.move = FindUIAction(references, "Navigate");
            module.submit = FindUIAction(references, "Submit");
            module.cancel = FindUIAction(references, "Cancel");
            module.trackedDevicePosition = FindUIAction(references, "TrackedDevicePosition");
            module.trackedDeviceOrientation = FindUIAction(references, "TrackedDeviceOrientation");
        }
    }

    private static InputActionReference FindUIAction(InputActionReference[] references, string name) =>
        references.FirstOrDefault(reference => reference.action?.name == name && reference.action.actionMap.name == "UI");

    private static Light CreateLamp(Transform parent, string name, Vector3 position, float intensity, float range)
    {
        Light light = Add<Light>(name, parent);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = new Color(1f, 0.79f, 0.52f);
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        light.enabled = false;
        return light;
    }

    private static Transform Root(Scene scene, string name) => scene.GetRootGameObjects().Single(item => item.name == name).transform;

    private static T Add<T>(string name, Transform parent) where T : Component => Undo.AddComponent<T>(NewObject(name, parent));

    internal static GameObject NewObject(string name, Transform parent, params Type[] components)
    {
        GameObject item = new GameObject(name, components);
        item.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(item, UndoName);
        return item;
    }

    internal static void Bind(UnityEngine.Object target, params (string Field, UnityEngine.Object Value)[] references)
    {
        SerializedObject values = new SerializedObject(target);
        foreach (var reference in references)
            values.FindProperty(reference.Field).objectReferenceValue = reference.Value;

        values.ApplyModifiedProperties();
    }
}
