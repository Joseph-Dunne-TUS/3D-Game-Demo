using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class CheckpointGreyboxSetup
{
    private const string MenuPath = "Tools/Border Isolation/Set Up Checkpoint Greybox";
    private const string ScenePath = "Assets/_Game/Scenes/BorderIsolation.unity";
    private const string ActionPath = "Assets/InputSystem_Actions.inputactions";
    private const string SetupMarker = "===== CHECKPOINT GREYBOX SETUP =====";
    private const string UndoName = "Set Up Border Isolation Checkpoint Greybox";

    [MenuItem(MenuPath)]
    private static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
        {
            Debug.LogWarning("Open BorderIsolation.unity in Edit Mode and save or resolve its pending changes before running checkpoint greybox setup.");
            return;
        }

        try
        {
            Configure(scene);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Checkpoint greybox setup stopped: {exception.Message}");
        }
    }

    private static void Configure(Scene scene)
    {
        Transform playerParent = GetOrganizationRoot(scene, "===== PLAYER =====");
        Transform environment = GetOrganizationRoot(scene, "===== ENVIRONMENT =====");
        Transform ui = GetOrganizationRoot(scene, "===== UI =====");
        if (environment.Find(SetupMarker) != null)
        {
            Debug.Log("The checkpoint greybox is already set up. Existing scene objects were preserved.");
            return;
        }

        foreach (string zone in new[] { "RefugeeCamp", "Checkpoint", "AbandonedStreet" })
        {
            if (environment.Find(zone) != null)
                throw new InvalidOperationException($"The environment already contains {zone}. Resolve the naming collision before scaffolding.");
        }

        GameObject player = playerParent.Find("Player")?.gameObject;
        if (player == null || !player.TryGetComponent(out PlayerController _) ||
            !player.TryGetComponent(out CharacterController characterController))
            throw new InvalidOperationException("The configured Player and CharacterController could not be found under the PLAYER parent.");

        Camera camera = player.transform.Find("Main Camera")?.GetComponent<Camera>();
        Collider ground = environment.Find("Ground")?.GetComponent<Collider>();
        if (camera == null || ground == null || !ground.enabled)
            throw new InvalidOperationException("The Player's Main Camera and the environment's enabled Ground collider are required.");

        InputActionReference interact = GetInteractReference();
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null)
            throw new InvalidOperationException("Import TMP Essential Resources via Window > TextMeshPro > Import TMP Essential Resources, then run setup again.");

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("The URP Lit shader is unavailable.");

        Canvas existingCanvas = FindExistingCanvas(ui);
        if (player.TryGetComponent(out PlayerInteraction _))
            throw new InvalidOperationException("Player Interaction is already configured without a checkpoint greybox setup marker. Preserve or reconcile that component before generating the scaffold.");

        float floor = ground.bounds.max.y;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);

        try
        {
            NormalizeParentPosition(playerParent);
            NormalizeParentPosition(environment);
            NormalizeParentPosition(ui);

            CheckpointGreybox greybox = new CheckpointGreybox(floor, shader);
            greybox.Build(environment);
            EnsureSpawnClearance(player.transform, characterController, floor);

            InteractionUI interactionUI = BuildHud(ui, existingCanvas, font);
            PlayerInteraction interaction = Undo.AddComponent<PlayerInteraction>(player);
            SerializedObject wiring = new SerializedObject(interaction);
            wiring.FindProperty("viewCamera").objectReferenceValue = camera;
            wiring.FindProperty("interactionUI").objectReferenceValue = interactionUI;
            wiring.FindProperty("interact").objectReferenceValue = interact;
            wiring.ApplyModifiedProperties();

            GameObject marker = NewObject(SetupMarker, environment);
            marker.tag = "EditorOnly";
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save BorderIsolation.unity.");

            Undo.CollapseUndoOperations(group);
            Debug.Log("Checkpoint greybox setup saved. The HUD, interaction and test objects are configured.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static Transform GetOrganizationRoot(Scene scene, string name)
    {
        GameObject root = scene.GetRootGameObjects().SingleOrDefault(item => item.name == name);
        if (root == null || root.GetComponents<Component>().Length != 1)
            throw new InvalidOperationException($"Expected one Transform-only organizational parent named {name}.");

        if (root.transform.localRotation != Quaternion.identity || root.transform.localScale != Vector3.one)
            throw new InvalidOperationException($"Restore identity rotation and unit scale on {name} before setup.");

        return root.transform;
    }

    private static void NormalizeParentPosition(Transform root)
    {
        Vector3 offset = root.localPosition;
        if (offset == Vector3.zero)
            return;

        Undo.RegisterCompleteObjectUndo(root, UndoName);
        root.localPosition = Vector3.zero;
        foreach (Transform child in root)
        {
            Undo.RegisterCompleteObjectUndo(child, UndoName);
            child.localPosition += offset;
        }
    }

    private static void EnsureSpawnClearance(Transform player, CharacterController controller, float floor)
    {
        float scaledHalfHeight = controller.height * Mathf.Abs(player.lossyScale.y) * 0.5f;
        float bottom = player.TransformPoint(controller.center).y - scaledHalfHeight;
        if (player.TryGetComponent(out CapsuleCollider capsule) && capsule.enabled && capsule.direction == 1)
        {
            float capsuleBottom = player.TransformPoint(capsule.center).y -
                capsule.height * Mathf.Abs(player.lossyScale.y) * 0.5f;
            bottom = Mathf.Min(bottom, capsuleBottom);
        }

        if (bottom < floor + 0.05f)
        {
            Undo.RegisterCompleteObjectUndo(player, UndoName);
            player.position += Vector3.up * (floor + 0.05f - bottom);
        }

        Physics.SyncTransforms();
        Vector3 center = player.TransformPoint(controller.center);
        float radius = controller.radius * Mathf.Max(Mathf.Abs(player.lossyScale.x), Mathf.Abs(player.lossyScale.z));
        Vector3 halfSegment = player.up * Mathf.Max(0, scaledHalfHeight - radius);
        Collider[] overlaps = Physics.OverlapCapsule(center - halfSegment, center + halfSegment, radius,
            Physics.AllLayers, QueryTriggerInteraction.Ignore);
        if (overlaps.Any(collider => !collider.transform.IsChildOf(player)))
            throw new InvalidOperationException("The Player spawn overlaps solid geometry. Move the Player clear before running setup.");
    }

    private static InputActionReference GetInteractReference()
    {
        InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionPath);
        InputAction action = asset != null ? asset.FindAction("Player/Interact") : null;
        InputActionReference reference = action == null ? null : AssetDatabase.LoadAllAssetsAtPath(ActionPath)
            .OfType<InputActionReference>().FirstOrDefault(item => item.action == action);
        if (reference == null)
            throw new InvalidOperationException("The existing Player/Interact action reference could not be found.");

        return reference;
    }

    private static Canvas FindExistingCanvas(Transform ui)
    {
        Transform named = ui.Find("GameplayCanvas");
        if (named != null)
        {
            Canvas canvas = named.GetComponent<Canvas>();
            if (!IsSuitableCanvas(canvas))
                throw new InvalidOperationException("The existing GameplayCanvas does not match the required overlay and scaler settings.");

            return canvas;
        }

        return ui.GetComponentsInChildren<Canvas>(true).FirstOrDefault(IsSuitableCanvas);
    }

    private static bool IsSuitableCanvas(Canvas canvas)
    {
        return canvas != null && canvas.isRootCanvas && canvas.isActiveAndEnabled &&
            canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.TryGetComponent(out CanvasScaler scaler) &&
            scaler.enabled && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
            scaler.referenceResolution == new Vector2(1920, 1080) &&
            scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight &&
            Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f);
    }

    private static InteractionUI BuildHud(Transform ui, Canvas existingCanvas, TMP_FontAsset font)
    {
        Canvas canvas = existingCanvas;
        if (canvas == null)
        {
            GameObject root = NewObject("GameplayCanvas", ui, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        if (canvas.transform.Find("Interaction HUD") != null)
            throw new InvalidOperationException("The selected Canvas already has an Interaction HUD child.");

        GameObject hud = NewObject("Interaction HUD", canvas.transform, typeof(RectTransform), typeof(InteractionUI));
        RectTransform hudRect = (RectTransform)hud.transform;
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        RectTransform crosshair = CenteredRect("Crosshair", hud.transform, Vector2.zero, new Vector2(12, 12));
        AddCrosshairLine(crosshair, "Horizontal", new Vector2(12, 2));
        AddCrosshairLine(crosshair, "Vertical", new Vector2(2, 12));

        RectTransform prompt = CenteredRect("Interaction Prompt", hud.transform, new Vector2(0, -38), new Vector2(480, 36));
        TextMeshProUGUI label = Undo.AddComponent<TextMeshProUGUI>(prompt.gameObject);
        label.font = font;
        label.fontSize = 23;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = string.Empty;
        prompt.gameObject.SetActive(false);

        InteractionUI interactionUI = hud.GetComponent<InteractionUI>();
        SerializedObject wiring = new SerializedObject(interactionUI);
        wiring.FindProperty("promptText").objectReferenceValue = label;
        wiring.ApplyModifiedProperties();
        return interactionUI;
    }

    private static RectTransform CenteredRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)NewObject(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void AddCrosshairLine(RectTransform crosshair, string name, Vector2 size)
    {
        RectTransform rect = CenteredRect(name, crosshair, Vector2.zero, size);
        Image line = Undo.AddComponent<Image>(rect.gameObject);
        line.color = Color.white;
        line.raycastTarget = false;
    }

    internal static void AddTest(GameObject root, Renderer display, string prompt)
    {
        TestInteractable interactable = Undo.AddComponent<TestInteractable>(root);
        SerializedObject wiring = new SerializedObject(interactable);
        wiring.FindProperty("prompt").stringValue = prompt;
        wiring.FindProperty("targetRenderer").objectReferenceValue = display;
        wiring.ApplyModifiedProperties();
    }

    internal static GameObject NewObject(string name, Transform parent, params Type[] components)
    {
        GameObject item = new GameObject(name, components);
        item.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(item, UndoName);
        return item;
    }
}
