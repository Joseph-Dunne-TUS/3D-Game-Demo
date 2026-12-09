using System;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

internal static class CampManagementCanvas
{
    private static readonly Color Ink = new Color32(27, 38, 40, 250);
    private static readonly Color Plate = new Color32(38, 53, 56, 240);
    private static readonly Color Accent = new Color32(231, 173, 100, 255);
    private static readonly Color Foreground = new Color32(247, 244, 232, 255);

    internal static CampManagementUI BuildTerminal(Transform canvas, TMP_FontAsset font, CampManager camp, DayManager days,
        GameManager game, PlayerController player, PlayerInteraction interaction, GameObject interactionHud)
    {
        RectTransform root = Stretch("Camp Management", canvas);
        CampManagementUI terminal = Undo.AddComponent<CampManagementUI>(root.gameObject);
        RectTransform panel = Stretch("Camp Management Panel", root);
        Fill(panel, new Color32(12, 17, 18, 188));
        RectTransform card = Rect("Terminal Window", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940, 600));
        Fill(card, Ink);
        Label("Terminal Title", card, font, "Camp management", 44, new Vector2(32, -25), new Vector2(660, 60), Accent);
        RectTransform stock = Rect("Camp Resource Card", card, new Vector2(0, 1), new Vector2(32, -115), new Vector2(300, 360));
        Fill(stock, Plate);
        TMP_Text resources = Label("Terminal Resources", stock, font, "", 25, new Vector2(22, -24), new Vector2(256, 308), Foreground);
        UnityEngine.UI.Button food = CreateButton("Buy Food", card, font, "Buy food", new Vector2(356, -115), 552, terminal.BuyFood);
        UnityEngine.UI.Button medicine = CreateButton("Buy Medicine", card, font, "Buy medicine", new Vector2(356, -174), 552, terminal.BuyMedicine);
        UnityEngine.UI.Button treatment = CreateButton("Treat Camp", card, font, "Treat camp", new Vector2(356, -233), 552, terminal.TreatCamp);
        UnityEngine.UI.Button research = CreateButton("Fund Research", card, font, "Fund vaccine research", new Vector2(356, -292), 552, terminal.FundResearch);
        TMP_Text scanner = Label("Scanner Availability", card, font, "Medical scanner · Coming soon", 22,
            new Vector2(356, -363), new Vector2(552, 36), Foreground);
        TMP_Text feedback = Label("Purchase Feedback", card, font, "", 23,
            new Vector2(356, -416), new Vector2(552, 52), Accent);
        TMP_Text shiftStatus = Label("Shift Status", card, font, "", 20,
            new Vector2(32, -516), new Vector2(622, 49), Foreground);
        UnityEngine.UI.Button endShift = CreateButton("End Shift", card, font, "End Shift", new Vector2(690, -505), 218, terminal.EndShift);
        endShift.interactable = false;
        CreateButton("Close Terminal", card, font, "Close", new Vector2(768, -29), 140, terminal.Close);
        CampManagementSetup.Bind(terminal, ("camp", camp), ("days", days), ("game", game), ("player", player),
            ("interaction", interaction), ("interactionHud", interactionHud), ("panel", panel.gameObject), ("resources", resources),
            ("feedback", feedback), ("shiftStatus", shiftStatus), ("scannerStatus", scanner), ("food", food), ("medicine", medicine),
            ("treatment", treatment), ("research", research), ("endShift", endShift));
        panel.gameObject.SetActive(false);
        return terminal;
    }

    internal static void BuildHud(Transform canvas, TMP_FontAsset font, CampManager camp, DayManager days,
        GameManager game, CampManagementUI terminal)
    {
        RectTransform root = Stretch("Camp HUD", canvas);
        CampHUD hud = Undo.AddComponent<CampHUD>(root.gameObject);
        RectTransform stock = Rect("Camp Resources", root, Vector2.one, new Vector2(-24, -23), new Vector2(390, 142));
        Fill(stock, Plate);
        TMP_Text resources = Label("Resource Values", stock, font, "", 23, new Vector2(18, -13), new Vector2(354, 124), Foreground);
        RectTransform objective = Rect("Current Objective", root, new Vector2(0.5f, 0), new Vector2(0, 27), new Vector2(650, 54));
        Fill(objective, Plate);
        TMP_Text objectiveText = Label("Objective Text", objective, font, "", 23, new Vector2(14, -4), new Vector2(622, 46), Foreground);
        objectiveText.alignment = TextAlignmentOptions.Center;
        CampManagementSetup.Bind(hud, ("camp", camp), ("days", days), ("game", game), ("terminal", terminal),
            ("panel", stock.gameObject), ("resources", resources), ("objective", objectiveText));
    }

    internal static GameResultUI BuildResults(Transform canvas, TMP_FontAsset font)
    {
        RectTransform root = Stretch("Game Result", canvas);
        GameResultUI results = Undo.AddComponent<GameResultUI>(root.gameObject);
        RectTransform panel = Stretch("Game Result Panel", root);
        Fill(panel, new Color32(12, 17, 18, 215));
        RectTransform card = Rect("Shift Report", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(670, 560));
        Fill(card, Ink);
        TMP_Text heading = Label("Result Heading", card, font, "", 49, new Vector2(36, -22), new Vector2(600, 67), Accent);
        TMP_Text details = Label("Final Statistics", card, font, "", 25, new Vector2(36, -102), new Vector2(600, 344), Foreground);
        CreateButton("Restart", card, font, "Restart", new Vector2(36, -465), 200, results.Restart);
        CampManagementSetup.Bind(results, ("panel", panel.gameObject), ("heading", heading), ("details", details));
        panel.gameObject.SetActive(false);
        return results;
    }

    private static UnityEngine.UI.Button CreateButton(string name, Transform parent, TMP_FontAsset font, string title,
        Vector2 position, float width, UnityAction action)
    {
        RectTransform rect = Rect(name, parent, new Vector2(0, 1), position, new Vector2(width, 49));
        UnityEngine.UI.Image image = Fill(rect, new Color32(99, 123, 108, 255));
        image.raycastTarget = true;
        UnityEngine.UI.Button button = Undo.AddComponent<UnityEngine.UI.Button>(rect.gameObject);
        button.targetGraphic = image;
        UnityEngine.UI.ColorBlock colors = button.colors;
        colors.highlightedColor = new Color32(255, 242, 197, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color32(185, 202, 189, 255);
        colors.disabledColor = new Color32(118, 126, 128, 170);
        button.colors = colors;
        TMP_Text label = Label("Label", rect, font, title, 22, new Vector2(12, -3), new Vector2(width - 24, 43), Foreground);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, string text, float size,
        Vector2 position, Vector2 dimensions, Color color)
    {
        RectTransform rect = Rect(name, parent, new Vector2(0, 1), position, dimensions);
        TextMeshProUGUI label = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.text = text;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.TopLeft;
        return label;
    }

    private static UnityEngine.UI.Image Fill(RectTransform rect, Color color)
    {
        UnityEngine.UI.Image image = Undo.AddComponent<UnityEngine.UI.Image>(rect.gameObject);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Stretch(string name, Transform parent)
    {
        RectTransform rect = (RectTransform)CampManagementSetup.NewObject(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)CampManagementSetup.NewObject(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
