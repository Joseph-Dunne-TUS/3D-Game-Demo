using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class NarrativeSetup
{
    private const string ScenePath = "Assets/_Game/Scenes/BorderIsolation.unity";
    private const string ContentPath = "Assets/_Game/ScriptableObjects/Checkpoint Narrative.asset";
    private const string Operation = "Set Up Narrative";
    private static readonly Color Ink = new Color32(14, 25, 28, 255);
    private static readonly Color Backing = new Color32(27, 44, 46, 250);
    private static readonly Color Text = new Color32(246, 244, 231, 255);
    private static readonly Color Accent = new Color32(176, 222, 186, 255);

    [MenuItem("Tools/Border Isolation/Set Up Narrative")]
    private static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
        {
            Debug.LogWarning("Open the saved BorderIsolation scene in Edit Mode before setting up narrative.");
            return;
        }

        try { Configure(scene); }
        catch (Exception exception) { Debug.LogError($"Narrative setup stopped: {exception.Message}"); }
    }

    private static void Configure(Scene scene)
    {
        Transform systems = Root(scene, "SYSTEMS");
        if (systems.GetComponentInChildren<NarrativeManager>(true) != null)
        {
            Debug.Log("Narrative is already configured. Existing scene objects and assets were preserved.");
            return;
        }

        Transform canvas = Root(scene, "UI").Find("GameplayCanvas");
        Transform environment = Root(scene, "ENVIRONMENT");
        Transform checkpoint = environment.Find("Checkpoint");
        Transform street = environment.Find("AbandonedStreet");
        Transform office = environment.Find("RefugeeCamp/Guard Office");
        Transform playerRoot = Root(scene, "PLAYER").Find("Player");
        GameManager game = systems.GetComponentInChildren<GameManager>();
        DayManager days = systems.GetComponentInChildren<DayManager>();
        CampManager camp = systems.GetComponentInChildren<CampManager>();
        SurvivorManager survivors = systems.GetComponentInChildren<SurvivorManager>();
        CampManagementUI terminal = canvas?.GetComponentInChildren<CampManagementUI>(true);
        CampHUD campHud = canvas?.GetComponentInChildren<CampHUD>(true);
        GameResultUI results = canvas?.GetComponentInChildren<GameResultUI>(true);
        Transform interactionHud = canvas?.Find("Interaction HUD");
        PlayerController player = playerRoot?.GetComponent<PlayerController>();
        PlayerInteraction interaction = playerRoot?.GetComponent<PlayerInteraction>();
        Collider ground = environment.Find("Ground")?.GetComponent<Collider>();
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (new UnityEngine.Object[] { game, days, camp, survivors, terminal, campHud, results, interactionHud,
                player, interaction, checkpoint, street, office, ground, font }.Any(item => item == null) ||
            canvas.GetComponent<GraphicRaycaster>() == null ||
            !scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<EventSystem>(true) != null))
            throw new InvalidOperationException("The existing gameplay systems, canvas, EventSystem, font and environment are required.");

        Transform report = results.transform.Find("Game Result Panel/Shift Report");
        if (report == null || report.Find("Result Heading") == null || report.Find("Final Statistics") == null || report.Find("Restart") == null)
            throw new InvalidOperationException("The existing result screen layout is required.");

        if (canvas.Find("Opening Briefing") != null || canvas.Find("Radio Transmissions") != null ||
            canvas.Find("Survivor Dialogue") != null || checkpoint.Find("Checkpoint 07 Sign") != null ||
            street.Find("Unsafe Zone Sign") != null || office.Find("Vaccine Research Sign") != null)
            throw new InvalidOperationException("Narrative scene objects already exist. Existing work was preserved.");

        SurvivorData[] profiles = Enumerable.Range(1, 9)
            .Select(number => AssetDatabase.LoadAssetAtPath<SurvivorData>($"Assets/_Game/ScriptableObjects/Survivors/Survivor_{number:00}.asset"))
            .ToArray();
        if (profiles.Any(profile => profile == null))
            throw new InvalidOperationException("The nine existing SurvivorData assets are required.");

        NarrativeContent content = LoadContent();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Operation);
        try
        {
            NarrativeManager narrative = Undo.AddComponent<NarrativeManager>(New("Narrative Manager", systems));
            RectTransform briefing = BuildBriefing(canvas, font, narrative);
            RectTransform radio = BuildRadio(canvas, font);
            SurvivorDialogueUI dialogue = BuildDialogue(canvas, font);
            briefing.SetAsLastSibling();
            Bind(narrative, ("content", content), ("days", days), ("survivors", survivors), ("camp", camp), ("game", game),
                ("player", player), ("interaction", interaction), ("terminal", terminal), ("interactionHud", interactionHud.gameObject),
                ("briefing", briefing.gameObject), ("survivorDialogue", dialogue), ("radio", radio.gameObject),
                ("sender", radio.Find("Sender").GetComponent<TMP_Text>()), ("subject", radio.Find("Transmission Title").GetComponent<TMP_Text>()),
                ("message", radio.Find("Message").GetComponent<TMP_Text>()));
            SerializedObject wiring = new SerializedObject(narrative);
            SerializedProperty crates = wiring.FindProperty("crates");
            SupplyCrate[] streetCrates = street.GetComponentsInChildren<SupplyCrate>(true);
            crates.arraySize = streetCrates.Length;
            for (int i = 0; i < streetCrates.Length; i++)
                crates.GetArrayElementAtIndex(i).objectReferenceValue = streetCrates[i];
            wiring.ApplyModifiedProperties();
            Bind(days, ("narrative", narrative));
            Bind(campHud, ("narrative", narrative));
            BuildEnding(results, (RectTransform)report, font, content, narrative);
            ApplyProfiles(profiles);

            float floor = ground.bounds.max.y;
            Sign("Checkpoint 07 Sign", checkpoint, font, new Vector3(-4.75f, floor + 1.91f, 7.57f), 0f, .0045f,
                "HUMANITARIAN RESPONSE NETWORK", "CHECKPOINT 07", "ALL SURVIVORS MUST UNDERGO SCREENING");
            Sign("Unsafe Zone Sign", street, font, new Vector3(4.75f, floor + 1.91f, 8.42f), 180f, .0045f,
                "INFECTED ACTIVITY REPORTED", "UNSAFE ZONE", "RETURN BEFORE EXPOSURE");
            Sign("Vaccine Research Sign", office, font, new Vector3(-12f, floor + 2.55f, -9.80f), 180f, .0040f,
                null, "VACCINE RESEARCH PROGRAM", "EMERGENCY FUNDING DEADLINE: DAY 03");

            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save the configured scene.");
            foreach (SurvivorData profile in profiles)
                AssetDatabase.SaveAssetIfDirty(profile);
            Undo.CollapseUndoOperations(group);
            Debug.Log("Narrative configured for Checkpoint 07.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static NarrativeContent LoadContent()
    {
        UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(ContentPath);
        if (existing != null)
            return existing as NarrativeContent ?? throw new InvalidOperationException("Another asset occupies the narrative content path.");

        NarrativeContent content = ScriptableObject.CreateInstance<NarrativeContent>();
        AssetDatabase.CreateAsset(content, ContentPath);
        return content;
    }

    private static RectTransform BuildBriefing(Transform canvas, TMP_FontAsset font, NarrativeManager narrative)
    {
        RectTransform root = Stretch("Opening Briefing", canvas);
        ImageColor(root, Ink, true);
        RectTransform card = Rect("Emergency Directive", root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1120, 856));
        ImageColor(card, Backing);
        ImageColor(Rect("Directive Accent", card, Vector2.up, Vector2.zero, new Vector2(1120, 5)), Accent);
        Label("Agency", card, font, "HUMANITARIAN RESPONSE NETWORK", 23, 56, -40, 1008, 34, Accent);
        Label("Game Title", card, font, "BORDER ISOLATION", 68, 56, -82, 1008, 86, Text).fontStyle = FontStyles.Bold;
        Label("Tagline", card, font, "Every life is a decision.", 31, 58, -175, 1008, 45, Text);
        Label("Directive Title", card, font, "EMERGENCY DIRECTIVE — CHECKPOINT 07", 25, 58, -234, 1008, 37, Accent);
        Label("Briefing Text", card, font,
            "It has been 47 days since the outbreak began.\nThe city has fallen. Thousands have been displaced, and our remaining refugee camps are struggling to survive.\nYou have been assigned to Checkpoint 07. Your duty is to screen incoming survivors, prevent infection from spreading and maintain the camp's resources.\nOur researchers believe a vaccine is possible, but emergency funding will cease in three days.\nProtect the camp. Support the research. Remember that every decision has consequences.",
            25, 58, -283, 1008, 325, Text);
        Label("Primary Objectives Title", card, font, "PRIMARY OBJECTIVES", 22, 58, -622, 1008, 32, Accent);
        Label("Primary Objectives", card, font,
            "• Screen incoming survivors.\n• Maintain camp stability and supplies.\n• Complete vaccine research within three days.",
            24, 58, -658, 1008, 98, Text);

        RectTransform buttonRect = Rect("Begin Shift", card, Vector2.up, new Vector2(58, -773), new Vector2(235, 55));
        Image image = ImageColor(buttonRect, Accent, true);
        Button button = Undo.AddComponent<Button>(buttonRect.gameObject);
        button.targetGraphic = image;
        UnityEventTools.AddPersistentListener(button.onClick, narrative.BeginShift);
        TMP_Text buttonText = Label("Begin Shift Label", buttonRect, font, "Begin Shift", 25, 0, 0, 235, 55, Ink);
        buttonText.alignment = TextAlignmentOptions.Center;
        root.gameObject.SetActive(false);
        return root;
    }

    private static RectTransform BuildRadio(Transform canvas, TMP_FontAsset font)
    {
        RectTransform root = Rect("Radio Transmissions", canvas, new Vector2(.5f, 1f), new Vector2(0, -122), new Vector2(670, 159));
        ImageColor(root, Backing);
        Label("Sender", root, font, "", 18, 19, -11, 630, 26, Accent);
        Label("Transmission Title", root, font, "", 25, 19, -39, 630, 31, Text).fontStyle = FontStyles.Bold;
        Label("Message", root, font, "", 22, 19, -75, 630, 78, Text);
        root.gameObject.SetActive(false);
        return root;
    }

    private static SurvivorDialogueUI BuildDialogue(Transform canvas, TMP_FontAsset font)
    {
        RectTransform root = Rect("Survivor Dialogue", canvas, new Vector2(.5f, 0f), new Vector2(0, 104), new Vector2(755, 145));
        ImageColor(root, Backing);
        TMP_Text name = Label("Survivor Name", root, font, "", 26, 19, -10, 716, 34, Text);
        name.fontStyle = FontStyles.Bold;
        TMP_Text occupation = Label("Background", root, font, "", 19, 19, -45, 716, 26, Accent);
        TMP_Text words = Label("Arrival Dialogue", root, font, "", 22, 19, -74, 716, 67, Text);
        SurvivorDialogueUI ui = Undo.AddComponent<SurvivorDialogueUI>(root.gameObject);
        Bind(ui, ("survivorName", name), ("background", occupation), ("dialogue", words));
        root.gameObject.SetActive(false);
        return ui;
    }

    private static void BuildEnding(GameResultUI results, RectTransform report, TMP_FontAsset font, NarrativeContent content, NarrativeManager narrative)
    {
        Undo.RecordObject(report, Operation);
        report.sizeDelta = new Vector2(1060, 626);
        Resize((RectTransform)report.Find("Result Heading"), new Vector2(36, -62), new Vector2(988, 72));
        Resize((RectTransform)report.Find("Final Statistics"), new Vector2(629, -166), new Vector2(390, 365));
        TMP_Text stats = report.Find("Final Statistics").GetComponent<TMP_Text>();
        Undo.RecordObject(stats, Operation);
        stats.fontSize = 23f;
        Resize((RectTransform)report.Find("Restart"), new Vector2(36, -548), new Vector2(200, 49));
        TMP_Text outcome = Label("Outcome Status", report, font, "", 21, 37, -28, 988, 32, Accent);
        TMP_Text story = Label("Narrative Ending", report, font, "", 26, 37, -154, 526, 376, Text);
        story.textWrappingMode = TextWrappingModes.Normal;
        story.overflowMode = TextOverflowModes.Truncate;
        Label("Report Statistics Title", report, font, "CAMPAIGN STATISTICS", 20, 629, -134, 390, 30, Accent);
        Bind(results, ("outcome", outcome), ("story", story), ("content", content), ("narrative", narrative));
    }

    private static void ApplyProfiles(SurvivorData[] profiles)
    {
        (string Name, string Background, string Dialogue)[] copy =
        {
            ("Daniel Mercer", "Construction worker", "I haven't eaten properly in two days. I heard this place was still taking people in. Please tell me that's true."),
            ("Sarah Bennett", "Former hospital nurse", "I was helping evacuate the hospital when everything went wrong. If you let me in, I can help your medical team."),
            ("Ethan Cole", "Searching for his family", "My sister was heading towards this camp. I haven't heard from her since. I just need somewhere safe to look for her."),
            ("Marcus Reed", "Former security officer", "I used to protect a supply convoy. We were separated when the infected attacked. I'm the only one who made it this far."),
            ("Olivia Hayes", "Schoolteacher", "We tried to shelter in the school, but we ran out of supplies. I don't have anywhere else to go."),
            ("Thomas Ward", "Delivery driver", "I've been moving between abandoned buildings for days. I thought I would never find another working checkpoint."),
            ("Nathan Brooks", "Refugee from the northern settlement", "I walked here from the northern settlement. Everyone started getting sick, but I feel fine. Please, just let me rest."),
            ("Emily Foster", "University student", "I caught my sleeve climbing through a broken window. I didn't stop to look. You can check if you need to."),
            ("David Miller", "Former mechanic", "I haven't slept in nearly three days. My eyes are burning, but I'm not sick. You can check if you need to.")
        };
        for (int i = 0; i < profiles.Length; i++)
        {
            SerializedObject fields = new SerializedObject(profiles[i]);
            fields.FindProperty("displayName").stringValue = copy[i].Name;
            fields.FindProperty("background").stringValue = copy[i].Background;
            fields.FindProperty("dialogue").stringValue = copy[i].Dialogue;
            fields.ApplyModifiedProperties();
        }
    }

    private static void Sign(string name, Transform parent, TMP_FontAsset font, Vector3 position, float yaw, float scale,
        string agency, string heading, string notice)
    {
        RectTransform root = (RectTransform)New(name, parent, typeof(RectTransform), typeof(Canvas)).transform;
        root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        root.sizeDelta = new Vector2(610, agency == null ? 111 : 150);
        root.localScale = Vector3.one * scale;
        root.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        RectTransform face = Stretch("Sign Face", root);
        ImageColor(face, Ink);
        if (agency != null)
            Label("Sign Agency", face, font, agency, 26, 12, -9, 586, 35, Accent).alignment = TextAlignmentOptions.Center;
        Label("Sign Heading", face, font, heading, 36, 12, agency == null ? -9 : -45, 586, 48, Text)
            .alignment = TextAlignmentOptions.Center;
        Label("Sign Notice", face, font, notice, 24, 12, agency == null ? -60 : -101, 586, 41, Accent)
            .alignment = TextAlignmentOptions.Center;
    }

    private static void Resize(RectTransform rect, Vector2 offset, Vector2 size)
    {
        Undo.RecordObject(rect, Operation);
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
    }

    private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, string words, float size,
        float x, float y, float width, float height, Color color)
    {
        RectTransform rect = Rect(name, parent, Vector2.up, new Vector2(x, y), new Vector2(width, height));
        TMP_Text text = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        text.font = font;
        text.fontSize = size;
        text.text = words;
        text.color = color;
        text.raycastTarget = false;
        text.richText = false;
        return text;
    }

    private static Image ImageColor(RectTransform rect, Color color, bool raycast = false)
    {
        Image image = Undo.AddComponent<Image>(rect.gameObject);
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        RectTransform rect = (RectTransform)New(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        return rect;
    }

    private static RectTransform Stretch(string name, Transform parent)
    {
        RectTransform rect = (RectTransform)New(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Transform Root(Scene scene, string name) =>
        scene.GetRootGameObjects().Single(root => root.name == $"===== {name} =====").transform;

    private static GameObject New(string name, Transform parent, params Type[] components) =>
        CampManagementSetup.NewObject(name, parent, components);

    private static void Bind(UnityEngine.Object target, params (string Field, UnityEngine.Object Value)[] references) =>
        CampManagementSetup.Bind(target, references);
}
