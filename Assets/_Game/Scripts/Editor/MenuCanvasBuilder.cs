using System;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal sealed class MenuCanvasBuilder
{
    private const string Operation = "Set Up Menus";
    private static readonly Color Ink = new Color32(17, 24, 24, 255);
    private static readonly Color Panel = new Color32(36, 52, 48, 255);
    private static readonly Color Control = new Color32(59, 76, 67, 255);
    private static readonly Color Text = new Color32(249, 246, 232, 255);
    private static readonly Color Secondary = new Color32(199, 215, 200, 255);
    private static readonly Color Accent = new Color32(223, 164, 112, 255);
    private static readonly Vector2 TopLeft = Vector2.up;
    private readonly TMP_FontAsset font;

    internal MenuCanvasBuilder(TMP_FontAsset font) =>
        this.font = font != null ? font : throw new InvalidOperationException("The existing TextMeshPro font is required.");

    internal GameObject MainMenu(Transform canvas, MainMenuUI menu)
    {
        RectTransform root = Modal("Main Menu", canvas, Ink);
        RectTransform card = Card(root, new Vector2(1230, 598));
        Label("Agency", card, "HUMANITARIAN RESPONSE NETWORK", 23, 64, -97, 630, 34, Secondary);
        Label("Checkpoint", card, "CHECKPOINT 07", 24, 64, -145, 630, 36, Accent);
        Label("Game Title", card, "BORDER\nISOLATION", 86, 62, -197, 650, 200, Text).fontStyle = FontStyles.Bold;
        Label("Tagline", card, "Every life is a decision.", 31, 65, -428, 640, 45, Text);
        Label("Version", card, "v0.1.0", 22, 65, -530, 180, 33, Secondary);
        var actions = new (string Label, UnityAction Action)[]
        {
            ("Start Game", menu.StartGame), ("Settings", menu.OpenSettings), ("How to Play", menu.OpenControls),
            ("Credits", menu.OpenCredits), ("Quit Game", menu.Quit)
        };
        for (int i = 0; i < actions.Length; i++)
            Button(card, actions[i].Label, new Vector2(757, -102 - 80 * i), new Vector2(393, 61), actions[i].Action, i == 0);
        return root.gameObject;
    }

    internal GameObject Pause(Transform canvas, PauseMenuUI menu)
    {
        RectTransform root = Modal("Pause Menu", canvas);
        RectTransform card = Card(root, new Vector2(580, 672));
        Title(card, "PAUSED", 470);
        var actions = new (string Label, UnityAction Action)[]
        {
            ("Resume", menu.Resume), ("Settings", menu.OpenSettings), ("How to Play", menu.OpenControls),
            ("Restart Campaign", menu.RequestRestart), ("Main Menu", menu.RequestMainMenu), ("Quit Game", menu.Quit)
        };
        for (int i = 0; i < actions.Length; i++)
            Button(card, actions[i].Label, new Vector2(56, -130 - 80 * i), new Vector2(468, 59), actions[i].Action, i == 0);
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    internal GameObject Confirmation(Transform canvas, PauseMenuUI menu)
    {
        RectTransform root = Modal("Confirmation Panel", canvas);
        RectTransform card = Card(root, new Vector2(680, 300));
        Title(card, "LEAVE CAMPAIGN?", 580);
        Label("Confirmation Message", card, "Your current campaign progress will be lost. Continue?", 27, 55, -123, 570, 63, Text);
        Button(card, "Cancel", new Vector2(54, -216), new Vector2(265, 55), menu.Back);
        Button(card, "Confirm", new Vector2(360, -216), new Vector2(265, 55), menu.Confirm, true);
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    internal SettingsUI Settings(Transform canvas, UnityAction back)
    {
        RectTransform root = Modal("Settings Panel", canvas);
        RectTransform card = Card(root, new Vector2(860, 710));
        Title(card, "SETTINGS", 750);
        (Slider volume, TMP_Text volumeValue) = SettingSlider(card, "Master volume", 145, 0, 100);
        (Slider sensitivity, TMP_Text sensitivityValue) = SettingSlider(card, "Mouse sensitivity", 221, 25, 250);
        (Slider fov, TMP_Text fovValue) = SettingSlider(card, "Field of view", 297, 60, 100);
        Label("Resolution Label", card, "Resolution", 27, 55, -375, 370, 45, Text);
        TMP_Dropdown resolution = Dropdown(card, new Vector2(468, -372));
        Toggle fullscreen = SettingToggle(card, "Fullscreen", 451);
        Toggle vSync = SettingToggle(card, "VSync", 521);

        SettingsUI ui = Undo.AddComponent<SettingsUI>(root.gameObject);
        MenuSetup.Bind(ui, ("volume", volume), ("sensitivity", sensitivity), ("fieldOfView", fov),
            ("volumeValue", volumeValue), ("sensitivityValue", sensitivityValue), ("fieldOfViewValue", fovValue),
            ("resolution", resolution), ("fullscreen", fullscreen), ("vSync", vSync));
        Button(card, "Back", new Vector2(55, -618), new Vector2(220, 55), back);
        Button(card, "Restore Defaults", new Vector2(518, -618), new Vector2(287, 55), ui.RestoreDefaults);
        root.gameObject.SetActive(false);
        return ui;
    }

    internal GameObject Controls(Transform canvas, UnityAction back)
    {
        RectTransform root = Modal("How To Play Panel", canvas);
        RectTransform card = Card(root, new Vector2(1240, 755));
        Title(card, "HOW TO PLAY", 1130);
        Label("Controls Heading", card, "CONTROLS", 24, 55, -130, 500, 35, Accent);
        Label("Checkpoint Duties Heading", card, "CHECKPOINT DUTIES", 24, 653, -130, 515, 35, Accent);
        string[] keys =
        {
            "WASD", "Mouse", "E", "1", "2", "3", "Left Mouse Button", "H", "Escape"
        };
        string[] actions =
        {
            "Move", "Look around", "Interact / Examine", "Admit survivor", "Reject survivor",
            "Equip / Holster medical scanner", "Scan survivor", "Heal inside the protected camp", "Pause / Close menu"
        };
        for (int i = 0; i < keys.Length; i++)
        {
            Label(keys[i], card, keys[i], 22, 55, -183 - i * 49, 206, 35, Secondary);
            Label(actions[i], card, actions[i], 22, 269, -183 - i * 49, 346, 35, Text);
        }

        Label("Field Instructions", card,
            "Inspect incoming survivors for signs of infection before admitting or rejecting them.\n" +
            "Correct decisions provide funding. Incorrect decisions can compromise camp stability.\n" +
            "Use the camp terminal to purchase food, medicine, medical equipment and vaccine research. The scanner can detect elevated temperatures that may indicate infection.\n" +
            "Explore the abandoned street for supplies. Avoid the infected and return to the protected camp to heal with medicine.\n" +
            "Complete vaccine research before the end of Day 3 while maintaining camp stability.",
            23, 653, -181, 529, 466, Text).paragraphSpacing = 9;
        Button(card, "Back", new Vector2(55, -665), new Vector2(220, 55), back);
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    internal GameObject Credits(Transform canvas, UnityAction back)
    {
        RectTransform root = Modal("Credits Panel", canvas);
        RectTransform card = Card(root, new Vector2(960, 737));
        Title(card, "CREDITS", 850);
        Label("Project Credit", card, "Border Isolation", 34, 55, -130, 850, 43, Text);
        Label("Project Description", card, "A narrative-driven quarantine management and survival vertical slice.", 24, 55, -181, 850, 40, Secondary);
        Label("Developer and Engine", card, "Developed by: [Developer Name]\nEngine: Unity", 24, 55, -239, 850, 69, Text);
        var creditLines = new (string Label, string Value)[]
        {
            ("Programming and game design", "[Add contributor names]"),
            ("Art and environment assets", "Synty Studios — POLYGON Adventure (street supply crates)"),
            ("Audio assets", "[Add audio credits]"),
            ("Additional tools and acknowledgements", "[Add tools, contributors and acknowledgements]")
        };
        for (int i = 0; i < creditLines.Length; i++)
        {
            int y = -329 - i * 76;
            Label(creditLines[i].Label, card, creditLines[i].Label, 23, 55, y, 850, 31, Accent);
            Label(creditLines[i].Label + " Credit", card, creditLines[i].Value, 22, 55, y - 31, 850, 31, Text);
        }
        Button(card, "Back", new Vector2(55, -648), new Vector2(220, 55), back);
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    private (Slider, TMP_Text) SettingSlider(Transform card, string name, int y, int min, int max)
    {
        Label(name + " Label", card, name, 27, 55, -y, 350, 48, Text);
        GameObject go = DefaultControls.CreateSlider(default);
        RectTransform rect = AttachControl(go, name, card, new Vector2(404, -y - 2), new Vector2(292, 42));
        Slider slider = go.GetComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = true;
        rect.Find("Background").GetComponent<Image>().color = Ink;
        slider.fillRect.GetComponent<Image>().color = Secondary;
        slider.handleRect.GetComponent<Image>().color = Accent;
        TMP_Text value = Label(name + " Value", card, "", 25, 718, -y, 87, 47, Accent);
        value.alignment = TextAlignmentOptions.MidlineRight;
        return (slider, value);
    }

    private Toggle SettingToggle(Transform card, string name, int y)
    {
        Label(name + " Label", card, name, 27, 55, -y, 400, 45, Text);
        GameObject go = DefaultControls.CreateToggle(default);
        RectTransform rect = AttachControl(go, name, card, new Vector2(753, -y), new Vector2(50, 44));
        UnityEngine.Object.DestroyImmediate(rect.Find("Label").gameObject);
        RectTransform box = (RectTransform)rect.Find("Background");
        Place(box, TopLeft, new Vector2(2, 0), new Vector2(44, 44));
        box.GetComponent<Image>().color = Control;
        RectTransform checkmark = (RectTransform)box.Find("Checkmark");
        Place(checkmark, new Vector2(.5f, .5f), Vector2.zero, new Vector2(22, 22));
        checkmark.GetComponent<Image>().color = Accent;
        return go.GetComponent<Toggle>();
    }

    private TMP_Dropdown Dropdown(Transform card, Vector2 position)
    {
        GameObject go = TMP_DefaultControls.CreateDropdown(default);
        RectTransform rect = AttachControl(go, "Display Resolution", card, position, new Vector2(337, 48));
        go.GetComponent<Image>().color = Control;
        var dropdown = go.GetComponent<TMP_Dropdown>();
        foreach (TMP_Text label in go.GetComponentsInChildren<TMP_Text>(true))
        {
            label.font = font;
            label.fontSize = 23;
            label.color = Text;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.MidlineLeft;
        }
        dropdown.template.GetComponent<Image>().color = Ink;
        dropdown.template.sizeDelta = new Vector2(0, 260);
        RectTransform item = (RectTransform)dropdown.itemText.transform.parent;
        item.sizeDelta = new Vector2(0, 44);
        item.Find("Item Background").GetComponent<Image>().color = Control;
        RectTransform checkmark = (RectTransform)item.Find("Item Checkmark");
        checkmark.GetComponent<Image>().color = Accent;
        checkmark.sizeDelta = new Vector2(10, 10);
        checkmark.anchoredPosition = new Vector2(15, 0);
        dropdown.itemText.rectTransform.offsetMin = new Vector2(31, 0);
        RectTransform arrow = (RectTransform)rect.Find("Arrow");
        arrow.GetComponent<Image>().enabled = false;
        TMP_Text caret = Label("Open Resolutions", rect, "v", 20, 286, -8, 41, 32, Accent);
        caret.alignment = TextAlignmentOptions.Center;
        return dropdown;
    }

    internal Button Button(Transform parent, string name, Vector2 position, Vector2 size, UnityAction action, bool primary = false)
    {
        RectTransform rect = Rect(name, parent, TopLeft, position, size);
        Image backing = Fill(rect, primary ? Accent : Control, true);
        Button button = Undo.AddComponent<Button>(rect.gameObject);
        button.targetGraphic = backing;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color32(221, 237, 222, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color32(189, 199, 190, 255);
        colors.fadeDuration = .07f;
        button.colors = colors;
        TMP_Text text = Label(name + " Label", rect, name, 25, 0, 0, size.x, size.y, primary ? Ink : Text);
        text.alignment = TextAlignmentOptions.Center;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    private void Title(RectTransform card, string title, float width) =>
        Label("Heading", card, title, 46, 55, -42, width, 59, Text).fontStyle = FontStyles.Bold;

    private static RectTransform Card(RectTransform parent, Vector2 size)
    {
        RectTransform card = Rect("Menu Card", parent, new Vector2(.5f, .5f), Vector2.zero, size);
        Fill(card, Panel);
        Fill(Rect("Accent Rule", card, TopLeft, Vector2.zero, new Vector2(size.x, 5)), Accent);
        return card;
    }

    private static RectTransform Modal(string name, Transform parent, Color? color = null)
    {
        RectTransform root = (RectTransform)New(name, parent, typeof(RectTransform)).transform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        Fill(root, color ?? new Color32(13, 19, 19, 246), true);
        return root;
    }

    private TMP_Text Label(string name, Transform parent, string words, float size,
        float x, float y, float width, float height, Color color)
    {
        RectTransform rect = Rect(name, parent, TopLeft, new Vector2(x, y), new Vector2(width, height));
        TMP_Text label = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        label.font = font;
        label.fontSize = size;
        label.text = words;
        label.color = color;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        label.raycastTarget = false;
        return label;
    }

    private static Image Fill(RectTransform rect, Color color, bool raycast = false)
    {
        var image = Undo.AddComponent<Image>(rect.gameObject);
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)New(name, parent, typeof(RectTransform)).transform;
        Place(rect, anchor, position, size);
        return rect;
    }

    private static RectTransform AttachControl(GameObject go, string name, Transform parent, Vector2 position, Vector2 size)
    {
        Undo.RegisterCreatedObjectUndo(go, Operation);
        go.name = name;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        Place(rect, TopLeft, position, size);
        return rect;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    internal static GameObject New(string name, Transform parent, params Type[] components)
    {
        var go = new GameObject(name, components);
        if (parent != null) go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, Operation);
        return go;
    }
}
