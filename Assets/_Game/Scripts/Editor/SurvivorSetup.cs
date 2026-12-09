using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class SurvivorSetup
{
    private const string ScenePath = "Assets/_Game/Scenes/BorderIsolation.unity";
    private const string InputPath = "Assets/InputSystem_Actions.inputactions";
    private const string ProfileFolder = "Assets/_Game/ScriptableObjects/Survivors";
    private const string UndoName = "Set Up Survivor Inspection";

    [MenuItem("Tools/Border Isolation/Set Up Survivor Inspection")]
    private static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
        {
            Debug.LogWarning("Open BorderIsolation.unity in Edit Mode and resolve its unsaved changes before setting up survivor inspection.");
            return;
        }

        try
        {
            Configure(scene);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Survivor inspection setup stopped: {exception.Message}");
        }
    }

    private static void Configure(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        Transform systems = Organization(roots, "===== SYSTEMS =====");
        Transform npcs = Organization(roots, "===== NPCS =====");
        Transform existingManager = systems != null ? systems.Find("SurvivorManager") : null;
        if (existingManager != null && existingManager.TryGetComponent(out SurvivorManager _))
        {
            Debug.Log("Survivor inspection is already set up. Existing assets and scene objects were preserved.");
            return;
        }

        Transform environment = Organization(roots, "===== ENVIRONMENT =====");
        Transform playerParent = Organization(roots, "===== PLAYER =====");
        Transform ui = Organization(roots, "===== UI =====");
        Transform checkpoint = environment?.Find("Checkpoint");
        Transform waiting = checkpoint?.Find("SurvivorSpawnPoint");
        Transform inspection = checkpoint?.Find("InspectionPoint");
        Transform canvas = ui?.Find("GameplayCanvas");
        PlayerInteraction player = playerParent?.Find("Player")?.GetComponent<PlayerInteraction>();
        if (waiting == null || inspection == null || canvas == null || player == null ||
            !player.TryGetComponent(out CharacterController controller))
            throw new InvalidOperationException("The checkpoint markers, GameplayCanvas, and working player are required.");

        if (existingManager != null || canvas.Find("Survivor Inspection HUD") != null ||
            checkpoint.Find("Infection Guidelines") != null)
            throw new InvalidOperationException("A named inspection object already exists. Setup will preserve it.");

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null)
            throw new InvalidOperationException("Import TMP Essential Resources from Window > TextMeshPro before running setup.");

        InputActionReference admit = GetActionReference("SurvivorInspection/Admit");
        InputActionReference reject = GetActionReference("SurvivorInspection/Reject");
        SurvivorData[] profiles = CreateProfiles();
        SurvivorNPC prefab = SurvivorPrefabBuilder.GetOrCreate();

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        try
        {
            if (systems == null)
                systems = NewObject("===== SYSTEMS =====", null).transform;
            if (npcs == null)
                npcs = NewObject("===== NPCS =====", null).transform;

            SurvivorInspectionUI hud = BuildHud(canvas, font);
            BuildGuidelines(checkpoint, inspection, font);
            SurvivorManager manager = Undo.AddComponent<SurvivorManager>(NewObject("SurvivorManager", systems));
            SerializedObject wiring = new SerializedObject(manager);
            wiring.FindProperty("survivorPrefab").objectReferenceValue = prefab;
            wiring.FindProperty("npcRoot").objectReferenceValue = npcs;
            wiring.FindProperty("survivorSpawnPoint").objectReferenceValue = waiting;
            wiring.FindProperty("inspectionPoint").objectReferenceValue = inspection;
            wiring.FindProperty("player").objectReferenceValue = player;
            wiring.FindProperty("inspectionUI").objectReferenceValue = hud;
            wiring.FindProperty("admit").objectReferenceValue = admit;
            wiring.FindProperty("reject").objectReferenceValue = reject;
            SerializedProperty queue = wiring.FindProperty("startingProfiles");
            queue.arraySize = profiles.Length;
            for (int i = 0; i < profiles.Length; i++)
                queue.GetArrayElementAtIndex(i).objectReferenceValue = profiles[i];

            wiring.ApplyModifiedProperties();
            bool removedCapsule = RemoveRedundantCapsule(controller);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save BorderIsolation.unity.");

            Undo.CollapseUndoOperations(group);
            string colliderMessage = removedCapsule ? " Removed the redundant player CapsuleCollider." : string.Empty;
            Debug.Log($"Survivor inspection saved with {profiles.Length} profiles.{colliderMessage}");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static bool RemoveRedundantCapsule(CharacterController controller)
    {
        if (!controller.enabled || !controller.TryGetComponent(out CapsuleCollider capsule) || capsule.isTrigger ||
            capsule.direction != 1 || capsule.attachedRigidbody != null || capsule.center != controller.center ||
            capsule.sharedMaterial != controller.sharedMaterial || !Mathf.Approximately(capsule.height, controller.height) ||
            !Mathf.Approximately(capsule.radius, controller.radius) ||
            capsule.includeLayers.value != controller.includeLayers.value || capsule.excludeLayers.value != controller.excludeLayers.value)
            return false;

        Undo.DestroyObjectImmediate(capsule);
        return true;
    }

    private static Transform Organization(GameObject[] roots, string name)
    {
        GameObject root = roots.SingleOrDefault(item => item.name == name);
        if (root == null)
            return null;

        Transform transform = root.transform;
        if (root.GetComponents<Component>().Length != 1 || transform.localPosition != Vector3.zero ||
            transform.localRotation != Quaternion.identity || transform.localScale != Vector3.one)
            throw new InvalidOperationException($"{name} must be a Transform-only parent at identity.");

        return transform;
    }

    private static InputActionReference GetActionReference(string name)
    {
        InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
        InputAction action = asset?.FindAction(name);
        InputActionReference reference = action == null ? null : AssetDatabase.LoadAllAssetsAtPath(InputPath)
            .OfType<InputActionReference>().FirstOrDefault(item => item.action == action);
        return reference != null ? reference : throw new InvalidOperationException($"Missing input action reference {name}.");
    }

    private static SurvivorData[] CreateProfiles()
    {
        EnsureFolder("Assets/_Game", "ScriptableObjects");
        EnsureFolder("Assets/_Game/ScriptableObjects", "Survivors");
        return new[]
        {
            Profile(1, "Alex", false, 36.7f, "I came from the south road."),
            Profile(2, "Morgan", true, 38.6f, "It happened near the bridge.", (BodyRegion.RightArm, SymptomType.BiteMark)),
            Profile(3, "Sam", false, 36.8f, "I slipped climbing the fence.", (BodyRegion.LeftArm, SymptomType.Bruising)),
            Profile(4, "Casey", false, 37f, "The fence caught my jacket.", (BodyRegion.Torso, SymptomType.Scratch)),
            Profile(5, "River", true, 38.3f, "Can I sit down somewhere?", (BodyRegion.Neck, SymptomType.BiteMark)),
            Profile(6, "Jordan", true, 39.1f, "I haven't slept much.",
                (BodyRegion.Head, SymptomType.BloodshotEyes), (BodyRegion.Neck, SymptomType.SkinDiscoloration))
        };
    }

    private static SurvivorData Profile(int number, string displayName, bool infected, float temperature, string dialogue,
        params (BodyRegion Region, SymptomType Symptom)[] symptoms)
    {
        string path = $"{ProfileFolder}/Survivor_{number:00}.asset";
        UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
        if (existing != null)
            return existing as SurvivorData ?? throw new InvalidOperationException($"An unrelated asset occupies {path}.");

        SurvivorData profile = ScriptableObject.CreateInstance<SurvivorData>();
        SerializedObject values = new SerializedObject(profile);
        values.FindProperty("displayName").stringValue = displayName;
        values.FindProperty("infected").boolValue = infected;
        values.FindProperty("startingHealth").intValue = 100;
        values.FindProperty("temperature").floatValue = temperature;
        values.FindProperty("dialogue").stringValue = dialogue;
        SerializedProperty entries = values.FindProperty("symptoms");
        entries.arraySize = symptoms.Length;
        for (int i = 0; i < symptoms.Length; i++)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("region").enumValueIndex = (int)symptoms[i].Region;
            entry.FindPropertyRelative("symptom").enumValueIndex = (int)symptoms[i].Symptom;
        }

        values.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(profile, path);
        return profile;
    }

    internal static void EnsureFolder(string parent, string folder)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{folder}") && string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, folder)))
            throw new IOException($"Could not create {parent}/{folder}.");
    }

    private static SurvivorInspectionUI BuildHud(Transform canvas, TMP_FontAsset font)
    {
        RectTransform root = (RectTransform)NewObject("Survivor Inspection HUD", canvas, typeof(RectTransform)).transform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        RectTransform panel = Rect("Inspection Panel", root, new Vector2(0, 1), new Vector2(24, -24), new Vector2(405, 242));
        Background(panel, new Color32(20, 29, 30, 226));
        TextMeshProUGUI title = Label("Survivor Name and Number", panel, font, "", 25, new Vector2(0, 1), new Vector2(18, -13), new Vector2(369, 34));
        TextMeshProUGUI findings = Label("Examination Results", panel, font, "", 19, new Vector2(0, 1), new Vector2(18, -54), new Vector2(369, 141));
        Label("Decision Keys", panel, font, "[1] Admit     [2] Reject", 20, new Vector2(0, 1), new Vector2(18, -203), new Vector2(369, 27));
        panel.gameObject.SetActive(false);

        TextMeshProUGUI feedback = Label("Decision Feedback", root, font, "", 27, new Vector2(0.5f, 1), new Vector2(0, -27), new Vector2(610, 42));
        feedback.alignment = TextAlignmentOptions.Center;
        feedback.gameObject.SetActive(false);
        TextMeshProUGUI complete = Label("Batch Complete", root, font, "", 27, new Vector2(0.5f, 1), new Vector2(0, -73), new Vector2(610, 42));
        complete.alignment = TextAlignmentOptions.Center;
        complete.gameObject.SetActive(false);

        SurvivorInspectionUI hud = Undo.AddComponent<SurvivorInspectionUI>(root.gameObject);
        SerializedObject wiring = new SerializedObject(hud);
        wiring.FindProperty("inspectionPanel").objectReferenceValue = panel.gameObject;
        wiring.FindProperty("survivorHeading").objectReferenceValue = title;
        wiring.FindProperty("findings").objectReferenceValue = findings;
        wiring.FindProperty("feedback").objectReferenceValue = feedback;
        wiring.FindProperty("batchComplete").objectReferenceValue = complete;
        wiring.ApplyModifiedProperties();
        return hud;
    }

    private static void BuildGuidelines(Transform checkpoint, Transform inspection, TMP_FontAsset font)
    {
        GameObject sign = NewObject("Infection Guidelines", checkpoint, typeof(RectTransform), typeof(Canvas));
        RectTransform rect = (RectTransform)sign.transform;
        rect.SetPositionAndRotation(inspection.position - inspection.forward * 1.8f - inspection.right * 3.15f + Vector3.up * 1.32f,
            Quaternion.LookRotation(-inspection.forward, Vector3.up));
        rect.localScale = Vector3.one * 0.0031f;
        rect.sizeDelta = new Vector2(690, 390);
        sign.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        Background(Rect("Sign Background", rect, new Vector2(0.5f, 0.5f), Vector2.zero, rect.sizeDelta), new Color32(24, 45, 47, 255));
        Label("Sign Heading", rect, font, "INFECTION GUIDELINES", 45, new Vector2(0, 1), new Vector2(30, -28), new Vector2(630, 57));
        Label("Sign Instructions", rect, font,
            "Bite marks indicate infection.\n\nScratches and bruises alone do not indicate infection.\n\nBloodshot eyes combined with skin discoloration indicate infection.",
            32, new Vector2(0, 1), new Vector2(30, -101), new Vector2(630, 267));
    }

    private static void Background(RectTransform target, Color color)
    {
        Image image = Undo.AddComponent<Image>(target.gameObject);
        image.color = color;
        image.raycastTarget = false;
    }

    private static TextMeshProUGUI Label(string name, Transform parent, TMP_FontAsset font, string text, float size,
        Vector2 anchor, Vector2 position, Vector2 dimensions)
    {
        RectTransform rect = Rect(name, parent, anchor, position, dimensions);
        TextMeshProUGUI label = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        label.font = font;
        label.fontSize = size;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;
        label.richText = false;
        label.text = text;
        return label;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)NewObject(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static GameObject NewObject(string name, Transform parent, params Type[] components)
    {
        GameObject item = new GameObject(name, components);
        if (parent != null)
            item.transform.SetParent(parent, false);

        Undo.RegisterCreatedObjectUndo(item, UndoName);
        return item;
    }
}
