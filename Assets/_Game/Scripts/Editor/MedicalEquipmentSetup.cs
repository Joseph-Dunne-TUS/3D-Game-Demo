using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class MedicalEquipmentSetup
{
    private const string ScenePath = "Assets/_Game/Scenes/BorderIsolation.unity";
    private const string InputPath = "Assets/InputSystem_Actions.inputactions";
    private const string PrefabPath = "Assets/_Game/Prefabs/Equipment/MedicalScanner.prefab";
    private const string MaterialFolder = "Assets/_Game/Materials/Medical Equipment";
    private const string ProfileFolder = "Assets/_Game/ScriptableObjects/Survivors";
    private const string UndoName = "Set Up Medical Equipment";

    [MenuItem("Tools/Border Isolation/Set Up Medical Equipment")]
    private static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
        {
            Debug.LogWarning("Open the saved BorderIsolation scene in Edit Mode before setting up medical equipment.");
            return;
        }

        try { Configure(scene); }
        catch (Exception exception) { Debug.LogError($"Medical equipment setup stopped: {exception.Message}"); }
    }

    private static void Configure(Scene scene)
    {
        Transform playerRoot = Root(scene, "===== PLAYER =====").Find("Player");
        if (playerRoot == null)
            throw new InvalidOperationException("The configured Player is required.");

        if (playerRoot.TryGetComponent(out PlayerEquipment _))
        {
            Debug.Log("Medical equipment is already configured. Existing scene objects and assets were preserved.");
            return;
        }

        Transform systems = Root(scene, "===== SYSTEMS =====");
        Transform canvas = Root(scene, "===== UI =====").Find("GameplayCanvas");
        Transform camera = playerRoot.Find("Main Camera");
        Transform sign = Root(scene, "===== ENVIRONMENT =====").Find("Checkpoint/Infection Guidelines");
        CampManager camp = systems.GetComponentInChildren<CampManager>();
        GameManager game = systems.GetComponentInChildren<GameManager>();
        DayManager days = systems.GetComponentInChildren<DayManager>();
        SurvivorManager survivors = systems.GetComponentInChildren<SurvivorManager>();
        CampManagementUI terminal = canvas?.GetComponentInChildren<CampManagementUI>(true);
        SurvivorInspectionUI inspection = canvas?.GetComponentInChildren<SurvivorInspectionUI>(true);
        PlayerController player = playerRoot.GetComponent<PlayerController>();
        PlayerInteraction interaction = playerRoot.GetComponent<PlayerInteraction>();
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (camera == null || sign == null || camp == null || game == null || days == null || survivors == null ||
            terminal == null || inspection == null || player == null || interaction == null || font == null)
            throw new InvalidOperationException("The existing player, camp, survivor, canvas, sign and TMP setup are required.");

        if (camera.Find("EquipmentHolder") != null || canvas.Find("Medical Scanner HUD") != null)
            throw new InvalidOperationException("An equipment holder or scanner HUD already exists. The existing setup was preserved.");

        SerializedObject schedule = new SerializedObject(days);
        SerializedProperty batches = schedule.FindProperty("dailyBatches");
        if (batches.arraySize != 2)
            throw new InvalidOperationException("Expected the two existing daily batches. The current schedule was preserved.");

        InputActionReference toggleAction = GetInput("ToggleScanner");
        InputActionReference scanAction = GetInput("Scan");
        SurvivorData[] newProfiles =
        {
            Profile(7, "Avery", true, 39.4f, "I feel warmer than usual."),
            Profile(8, "Cameron", false, 36.8f, "A loose fence wire caught my sleeve.", BodyRegion.RightArm, SymptomType.Scratch),
            Profile(9, "Drew", false, 37.2f, "I was up all night.", BodyRegion.Head, SymptomType.BloodshotEyes)
        };
        MedicalScanner prefab = GetOrCreateScanner();

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        try
        {
            Transform holder = NewObject("EquipmentHolder", camera).transform;
            holder.localPosition = new Vector3(0.30f, -0.215f, 0.62f);
            holder.localRotation = Quaternion.Euler(7f, -13f, -8f);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, holder);
            Undo.RegisterCreatedObjectUndo(model, UndoName);
            MedicalScanner scanner = model.GetComponent<MedicalScanner>();
            MedicalScannerUI hud = BuildHud(canvas, font);
            PlayerEquipment equipment = Undo.AddComponent<PlayerEquipment>(playerRoot.gameObject);
            Bind(equipment, ("camp", camp), ("game", game), ("survivors", survivors), ("player", player), ("interaction", interaction),
                ("scanner", scanner), ("scannerUI", hud), ("toggleScanner", toggleAction), ("scan", scanAction));

            MakeScannerButton(terminal);
            AddTemperatureField(inspection);
            UpdateSign(sign);
            batches.arraySize = 3;
            SerializedProperty profiles = batches.GetArrayElementAtIndex(2).FindPropertyRelative("profiles");
            profiles.arraySize = newProfiles.Length;
            for (int i = 0; i < newProfiles.Length; i++)
                profiles.GetArrayElementAtIndex(i).objectReferenceValue = newProfiles[i];

            schedule.FindProperty("camp").objectReferenceValue = camp;
            schedule.ApplyModifiedProperties();
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save the scene.");

            Undo.CollapseUndoOperations(group);
            Debug.Log("Medical scanner, advanced inspection and Day 3 are configured.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static SurvivorData Profile(int number, string name, bool infected, float temperature, string dialogue,
        BodyRegion region = BodyRegion.Head, SymptomType symptom = SymptomType.None)
    {
        string path = $"{ProfileFolder}/Survivor_{number:00}.asset";
        UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
        if (existing != null)
            return existing as SurvivorData ?? throw new InvalidOperationException($"An unrelated asset occupies {path}.");

        SurvivorData profile = ScriptableObject.CreateInstance<SurvivorData>();
        SerializedObject values = new SerializedObject(profile);
        values.FindProperty("displayName").stringValue = name;
        values.FindProperty("infected").boolValue = infected;
        values.FindProperty("startingHealth").intValue = 100;
        values.FindProperty("temperature").floatValue = temperature;
        values.FindProperty("dialogue").stringValue = dialogue;
        if (symptom != SymptomType.None)
        {
            SerializedProperty symptoms = values.FindProperty("symptoms");
            symptoms.arraySize = 1;
            SerializedProperty entry = symptoms.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("region").enumValueIndex = (int)region;
            entry.FindPropertyRelative("symptom").enumValueIndex = (int)symptom;
        }

        values.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(profile, path);
        return profile;
    }

    private static InputActionReference GetInput(string name)
    {
        InputActionReference result = AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>()
            .FirstOrDefault(reference => reference.action?.name == name && reference.action.actionMap.name == "MedicalEquipment");
        return result != null ? result : throw new InvalidOperationException($"Missing MedicalEquipment/{name} input action.");
    }

    private static MedicalScanner GetOrCreateScanner()
    {
        UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(PrefabPath);
        if (existing != null)
        {
            if (existing is GameObject prefab && prefab.TryGetComponent(out MedicalScanner scanner) && prefab.GetComponentInChildren<Collider>(true) == null)
                return scanner;

            throw new InvalidOperationException("The existing MedicalScanner prefab needs a scanner component and collider-free visuals.");
        }

        SurvivorSetup.EnsureFolder("Assets/_Game/Prefabs", "Equipment");
        SurvivorSetup.EnsureFolder("Assets/_Game/Materials", "Medical Equipment");
        Material shell = MaterialFor("Scanner Housing", "Universal Render Pipeline/Lit", new Color32(172, 181, 166, 255));
        Material rubber = MaterialFor("Scanner Grip", "Universal Render Pipeline/Lit", new Color32(45, 59, 57, 255));
        Material display = MaterialFor("Scanner Display", "Universal Render Pipeline/Unlit", new Color32(126, 211, 166, 255));

        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject root = new GameObject("MedicalScanner");
            SceneManager.MoveGameObjectToScene(root, preview);
            MedicalScanner scanner = root.AddComponent<MedicalScanner>();
            GameObject visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root.transform, false);
            Block(visuals.transform, "Housing", Vector3.zero, new Vector3(.105f, .103f, .19f), shell);
            Block(visuals.transform, "Sensor", new Vector3(0, .011f, .104f), new Vector3(.081f, .070f, .029f), rubber);
            Block(visuals.transform, "Handle", new Vector3(0, -.092f, .025f), new Vector3(.067f, .131f, .079f), rubber, -14f);
            Block(visuals.transform, "Display Bezel", new Vector3(0, .01f, -.101f), new Vector3(.085f, .059f, .018f), rubber);
            Block(visuals.transform, "Display", new Vector3(0, .01f, -.112f), new Vector3(.061f, .037f, .008f), display);
            Block(visuals.transform, "Status Button", new Vector3(0, -.029f, -.105f), new Vector3(.024f, .013f, .012f), rubber);
            SerializedObject wiring = new SerializedObject(scanner);
            wiring.FindProperty("visuals").objectReferenceValue = visuals;
            wiring.ApplyModifiedPropertiesWithoutUndo();
            visuals.SetActive(false);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return saved != null ? saved.GetComponent<MedicalScanner>() : throw new InvalidOperationException("Could not save MedicalScanner.prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static Material MaterialFor(string name, string shaderName, Color color)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
        if (existing != null)
            return existing as Material ?? throw new InvalidOperationException($"An unrelated asset occupies {path}.");

        Shader shader = Shader.Find(shaderName);
        if (shader == null)
            throw new InvalidOperationException($"Missing shader {shaderName}.");

        Material material = new Material(shader);
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material, float pitch = 0f)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
        Renderer renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void MakeScannerButton(CampManagementUI terminal)
    {
        SerializedObject values = new SerializedObject(terminal);
        TMP_Text label = (TMP_Text)values.FindProperty("scannerStatus").objectReferenceValue;
        if (label == null)
            throw new InvalidOperationException("The existing terminal scanner label is missing.");

        RectTransform labelRect = label.rectTransform;
        RectTransform wrapper = Rect("Buy Medical Scanner", labelRect.parent, labelRect.anchorMin, labelRect.anchoredPosition, new Vector2(labelRect.sizeDelta.x, 49));
        Undo.SetTransformParent(labelRect, wrapper, UndoName);
        Undo.RecordObject(labelRect, UndoName);
        labelRect.localScale = Vector3.one;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12, 0);
        labelRect.offsetMax = new Vector2(-12, 0);
        Undo.RecordObject(label, UndoName);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.text = "Buy medical scanner · 200 funding";
        label.raycastTarget = false;

        Image backing = Undo.AddComponent<Image>(wrapper.gameObject);
        backing.color = new Color32(99, 123, 108, 255);
        Button button = Undo.AddComponent<Button>(wrapper.gameObject);
        button.targetGraphic = backing;
        UnityEventTools.AddPersistentListener(button.onClick, terminal.BuyScanner);
        values.FindProperty("scanner").objectReferenceValue = button;
        values.ApplyModifiedProperties();
    }

    private static void AddTemperatureField(SurvivorInspectionUI inspection)
    {
        SerializedObject values = new SerializedObject(inspection);
        TMP_Text findings = (TMP_Text)values.FindProperty("findings").objectReferenceValue;
        RectTransform panel = (RectTransform)findings.transform.parent;
        RectTransform decisionKeys = (RectTransform)panel.Find("Decision Keys");
        Undo.RecordObject(panel, UndoName);
        Undo.RecordObject(decisionKeys, UndoName);
        panel.sizeDelta += new Vector2(0, 30);
        decisionKeys.anchoredPosition += new Vector2(0, -30);
        TMP_Text temperature = Label("Temperature", panel, findings.font, "Temperature: Not scanned", findings.fontSize,
            new Vector2(18, -202), new Vector2(369, 26));
        values.FindProperty("temperature").objectReferenceValue = temperature;
        values.ApplyModifiedProperties();
    }

    private static void UpdateSign(Transform sign)
    {
        TMP_Text instructions = sign.Find("Sign Instructions").GetComponent<TMP_Text>();
        RectTransform board = (RectTransform)sign.Find("Sign Background");
        Undo.RecordObject(sign, UndoName);
        Undo.RecordObject(board, UndoName);
        Undo.RecordObject(instructions, UndoName);
        Undo.RecordObject(instructions.rectTransform, UndoName);
        ((RectTransform)sign).sizeDelta = board.sizeDelta = new Vector2(780, 585);
        instructions.rectTransform.sizeDelta = new Vector2(720, 461);
        instructions.text = "Fictional checkpoint rules\n\n" +
            "Bite marks indicate infection.\n" +
            "Scratches and bruises alone do not indicate infection.\n" +
            "Bloodshot eyes combined with skin discoloration indicate infection.\n" +
            "A body temperature of 38 °C or higher indicates infection.\n" +
            "Normal temperature does not override other infection indicators.\n" +
            "Bloodshot eyes alone are inconclusive.";
    }

    private static MedicalScannerUI BuildHud(Transform canvas, TMP_FontAsset font)
    {
        GameObject root = NewObject("Medical Scanner HUD", canvas, typeof(RectTransform));
        RectTransform group = (RectTransform)root.transform;
        group.anchorMin = Vector2.zero;
        group.anchorMax = Vector2.one;
        group.offsetMin = group.offsetMax = Vector2.zero;
        MedicalScannerUI hud = Undo.AddComponent<MedicalScannerUI>(root);
        RectTransform panel = Rect("Scanner Status Panel", group, Vector2.zero, new Vector2(24, 27), new Vector2(470, 76));
        Image image = Undo.AddComponent<Image>(panel.gameObject);
        image.color = new Color32(38, 53, 56, 240);
        image.raycastTarget = false;
        TMP_Text display = Label("Scanner Status", panel, font, "", 22, new Vector2(15, -12), new Vector2(440, 57));
        Bind(hud, ("panel", panel.gameObject), ("display", display));
        panel.gameObject.SetActive(false);
        return hud;
    }

    private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, string text, float size, Vector2 position, Vector2 dimensions)
    {
        RectTransform rect = Rect(name, parent, new Vector2(0, 1), position, dimensions);
        TextMeshProUGUI label = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        label.font = font;
        label.fontSize = size;
        label.color = new Color32(247, 244, 232, 255);
        label.text = text;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 dimensions)
    {
        RectTransform rect = (RectTransform)NewObject(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        return rect;
    }

    private static GameObject NewObject(string name, Transform parent, params Type[] components) =>
        CampManagementSetup.NewObject(name, parent, components);

    private static void Bind(UnityEngine.Object target, params (string Field, UnityEngine.Object Value)[] references) =>
        CampManagementSetup.Bind(target, references);

    private static Transform Root(Scene scene, string name) => scene.GetRootGameObjects().Single(root => root.name == name).transform;
}
