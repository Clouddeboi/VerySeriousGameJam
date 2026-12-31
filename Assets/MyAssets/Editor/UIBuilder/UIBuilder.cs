using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Builds UI as real, saved scene objects / prefabs so they can be edited in the editor.
// "Build" only creates a UI that doesn't exist yet; "Rebuild" overwrites it after a confirmation.
// The theme is only read here, as the starting values.
public static class UIBuilder
{
    private const string PrefabDir = "Assets/MyAssets/UI/Prefabs";
    private static UITheme Theme => UITheme.Instance;

    [MenuItem("Tools/UI/Main Menu/Build")]
    private static void BuildMainMenu() => MainMenu(false);

    [MenuItem("Tools/UI/Main Menu/Rebuild (overwrite)")]
    private static void RebuildMainMenu() => MainMenu(true);

    [MenuItem("Tools/UI/Items Menu/Build")]
    private static void BuildItemsMenu() => ItemsMenu(false);

    [MenuItem("Tools/UI/Items Menu/Rebuild (overwrite)")]
    private static void RebuildItemsMenu() => ItemsMenu(true);

    // ---------- Main menu ----------

    private static void MainMenu(bool overwrite)
    {
        var existing = Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include);
        if (!PrepareRebuild(existing != null ? existing.gameObject : null, "Main Menu", overwrite)) return;

        // Old authored canvas stays in the scene, just switched off
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.transform.parent == null && c.transform.Find("MainMenuHolder") != null) c.gameObject.SetActive(false);

        EnsureEventSystem();
        var itemsView = Object.FindFirstObjectByType<ItemsMenuView>(FindObjectsInactive.Include);
        if (itemsView == null) itemsView = ItemsMenu(false);

        var canvas = RuntimeUI.CreateCanvas("MainMenuCanvas", 0);
        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Build Main Menu");
        var view = canvas.gameObject.AddComponent<MainMenuView>();
        view.ItemsMenu = itemsView;

        var title = RuntimeUI.CreateText(canvas.transform, Theme.MainMenuTitle, Theme.MainMenuTitleSize, TextAlignmentOptions.Center, Theme.MainMenuTitleColor);
        title.name = "Title";
        if (Theme.MainMenuTitleFont != null) title.font = Theme.MainMenuTitleFont;
        RuntimeUI.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -Theme.MainMenuTitleTopOffset), new Vector2(1500f, 300f));

        var column = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup));
        column.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)column.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, Theme.MainMenuButtonsTopOffset);
        rt.sizeDelta = Theme.StartButton.Size;
        var layout = column.GetComponent<VerticalLayoutGroup>();
        layout.spacing = Theme.MainMenuButtonSpacing;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperCenter;

        view.StartButton = MenuButton(column.transform, Theme.StartButton);
        view.ItemsButton = MenuButton(column.transform, Theme.ItemsButton);
        view.QuitButton = MenuButton(column.transform, Theme.QuitButton);

        Finish(canvas.gameObject);
    }

    private static Button MenuButton(Transform parent, MenuButtonStyle style)
    {
        var button = RuntimeUI.CreateButton(parent, style.Label, style.Size, style.Color, style.FontSize, style.Sprite);
        var label = button.GetComponentInChildren<TMP_Text>();
        label.color = style.TextColor;
        if (style.Font != null) label.font = style.Font;
        var element = button.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = style.Size.x;
        element.preferredHeight = style.Size.y;
        return button;
    }

    // ---------- Items menu ----------

    private static ItemsMenuView ItemsMenu(bool overwrite)
    {
        var existing = Object.FindFirstObjectByType<ItemsMenuView>(FindObjectsInactive.Include);
        if (!PrepareRebuild(existing != null ? existing.gameObject : null, "Items Menu", overwrite)) return existing;

        var cellPrefab = EnsurePrefab<ItemCellView>("ItemCell", overwrite, BuildCellPrefab);
        var sectionPrefab = EnsurePrefab<ItemsSectionView>("ItemsSection", overwrite, BuildSectionPrefab);

        var canvas = RuntimeUI.CreateCanvas("ItemsMenuCanvas", 400);
        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Build Items Menu");
        var view = canvas.gameObject.AddComponent<ItemsMenuView>();
        view.CellPrefab = cellPrefab;
        view.SectionPrefab = sectionPrefab;

        var panel = RuntimeUI.CreatePanel(canvas.transform, "Panel", Color.black);
        RuntimeUI.Stretch(panel);
        view.Panel = panel.gameObject;

        float topH = Theme.JournalTabHeight;
        var title = RuntimeUI.CreateText(panel, "Items", 44f, TextAlignmentOptions.MidlineLeft);
        title.name = "Title";
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.offsetMin = new Vector2(30f, -topH - 20f);
        title.rectTransform.offsetMax = new Vector2(-120f, -20f);

        var close = RuntimeUI.CreateButton(panel, "Close", new Vector2(80f, topH), Theme.CancelButtonColor, 30f);
        close.GetComponentInChildren<TMP_Text>().text = "X";
        RuntimeUI.Anchor((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(80f, topH));
        view.CloseButton = close;

        var viewport = RuntimeUI.CreatePanel(panel, "Viewport", new Color(0f, 0f, 0f, 0.01f));
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(20f, 20f);
        viewport.offsetMax = new Vector2(-20f, -topH - 40f);
        viewport.gameObject.AddComponent<RectMask2D>();

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var content = (RectTransform)contentGo.transform;
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        var column = contentGo.GetComponent<VerticalLayoutGroup>();
        column.spacing = 30f;
        column.padding = new RectOffset(10, 10, 10, 10);
        column.childControlWidth = column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        view.Content = content;

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 40f;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        Finish(canvas.gameObject);
        return view;
    }

    private static GameObject BuildSectionPrefab()
    {
        var root = new GameObject("ItemsSection", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var view = root.AddComponent<ItemsSectionView>();
        var v = root.GetComponent<VerticalLayoutGroup>();
        v.spacing = 10f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var header = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        header.transform.SetParent(root.transform, false);
        header.GetComponent<LayoutElement>().preferredHeight = 60f;
        var h = header.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 10f;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;

        view.Title = RuntimeUI.CreateText(header.transform, "Rarity", 40f, TextAlignmentOptions.MidlineLeft);
        view.Title.name = "Title";
        view.Title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        view.EnableAll = SectionButton(header.transform, "Enable all");
        view.DisableAll = SectionButton(header.transform, "Disable all");

        var gridGo = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        gridGo.transform.SetParent(root.transform, false);
        var grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = Theme.ItemsCellSize;
        grid.spacing = new Vector2(16f, 16f);
        grid.childAlignment = TextAnchor.UpperLeft;
        gridGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        view.Grid = (RectTransform)gridGo.transform;
        return root;
    }

    private static Button SectionButton(Transform parent, string text)
    {
        var button = RuntimeUI.CreateButton(parent, text, new Vector2(200f, 50f), Theme.JournalTabColor, 26f);
        button.gameObject.AddComponent<LayoutElement>().preferredWidth = 200f;
        return button;
    }

    private static GameObject BuildCellPrefab()
    {
        float border = Theme.ItemsBorderThickness;
        var root = RuntimeUI.CreatePanel(null, "ItemCell", Color.white);
        root.sizeDelta = Theme.ItemsCellSize;
        var view = root.gameObject.AddComponent<ItemCellView>();
        view.Border = root.GetComponent<Image>();
        view.Toggle = root.gameObject.AddComponent<Button>();
        view.Toggle.targetGraphic = view.Border;
        view.Toggle.transition = Selectable.Transition.None;

        var inner = RuntimeUI.CreatePanel(root, "Inner", Theme.ItemsCellBackground);
        RuntimeUI.Stretch(inner);
        inner.offsetMin = new Vector2(border, border);
        inner.offsetMax = new Vector2(-border, -border);
        view.Inner = inner.GetComponent<Image>();
        view.Inner.raycastTarget = false;

        var icon = RuntimeUI.CreatePanel(inner, "Icon", Color.white);
        RuntimeUI.Stretch(icon);
        icon.offsetMin = new Vector2(6f, 6f);
        icon.offsetMax = new Vector2(-6f, -6f);
        view.Icon = icon.GetComponent<Image>();
        view.Icon.preserveAspect = true;
        view.Icon.raycastTarget = false;

        view.NameLabel = RuntimeUI.CreateText(inner, "Item", 18f, TextAlignmentOptions.Center);
        view.NameLabel.name = "Name";
        RuntimeUI.Stretch(view.NameLabel.rectTransform);

        var box = RuntimeUI.CreatePanel(root, "Checkbox", Theme.ItemsCheckboxColor);
        RuntimeUI.Anchor(box, Vector2.one, new Vector2(-2f, -2f), new Vector2(Theme.ItemsCheckboxSize, Theme.ItemsCheckboxSize));
        box.GetComponent<Image>().raycastTarget = false;
        view.Checkbox = box.gameObject;
        var hollow = RuntimeUI.CreatePanel(box, "Hollow", Theme.ItemsCellBackground);
        RuntimeUI.Stretch(hollow);
        hollow.offsetMin = new Vector2(3f, 3f);
        hollow.offsetMax = new Vector2(-3f, -3f);
        hollow.GetComponent<Image>().raycastTarget = false;
        var check = RuntimeUI.CreatePanel(hollow, "Check", Theme.ItemsCheckboxColor);
        RuntimeUI.Stretch(check);
        check.offsetMin = new Vector2(3f, 3f);
        check.offsetMax = new Vector2(-3f, -3f);
        check.GetComponent<Image>().raycastTarget = false;
        view.Check = check.gameObject;

        view.OffTint = Theme.ItemsOffTint;
        return root.gameObject;
    }

    // ---------- Character select ----------

    [MenuItem("Tools/UI/Character Select/Build")]
    private static void BuildCharacterSelect() => CharacterSelect(false);

    [MenuItem("Tools/UI/Character Select/Rebuild (overwrite)")]
    private static void RebuildCharacterSelect() => CharacterSelect(true);

    private static void CharacterSelect(bool overwrite)
    {
        var host = Object.FindFirstObjectByType<CharacterSelectUI>(FindObjectsInactive.Include);
        var old = host != null ? host.transform.Find("CharacterSelectCanvas") : null;
        if (!PrepareRebuild(old != null ? old.gameObject : null, "Character Select", overwrite)) return;

        if (host == null)
        {
            host = new GameObject("CharacterSelect").AddComponent<CharacterSelectUI>();
            Undo.RegisterCreatedObjectUndo(host.gameObject, "Build Character Select");
        }

        if (Camera.main == null)
        {
            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.ScreenBackgroundColor;
            Undo.RegisterCreatedObjectUndo(cam.gameObject, "Create Camera");
        }
        EnsureEventSystem();

        var canvas = RuntimeUI.CreateCanvas("CharacterSelectCanvas", 0);
        canvas.transform.SetParent(host.transform, false);
        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Build Character Select");

        host.CardPrefab = EnsurePrefab<CardView>("CharacterCard", overwrite, () => BuildCardPrefab("CharacterCard", new Vector2(220f, 110f), 30f, UISound.Select));
        host.CardColor = Theme.CardColor;
        host.CardSelectedColor = Theme.CardSelectedColor;
        host.CardLockedColor = Theme.CardLockedColor;
        host.CardLockedTextColor = Theme.CardLockedTextColor;

        var root = RuntimeUI.CreatePanel(canvas.transform, "Background",
            Theme.ScreenBackground != null ? Color.white : Theme.ScreenBackgroundColor, Theme.ScreenBackground);
        RuntimeUI.Stretch(root);

        var title = RuntimeUI.CreateText(root, "Choose Your Hero", 64f, TextAlignmentOptions.Center);
        title.name = "Title";
        RuntimeUI.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1200f, 90f));

        var grid = RuntimeUI.CreatePanel(root, "CharacterGrid", Color.clear);
        grid.GetComponent<Image>().raycastTarget = false;
        RuntimeUI.Anchor(grid, new Vector2(0f, 0.5f), new Vector2(60f, -30f), new Vector2(980f, 760f));
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(220f, 110f);
        layout.spacing = new Vector2(16f, 16f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 4;
        layout.childAlignment = TextAnchor.UpperLeft;
        host.CardGrid = grid;

        var info = RuntimeUI.CreatePanel(root, "InfoPanel", Theme.PanelSprite != null ? Color.white : Theme.PanelColor, Theme.PanelSprite);
        RuntimeUI.Anchor(info, new Vector2(1f, 0.5f), new Vector2(-60f, -30f), new Vector2(760f, 760f));

        var portraitRt = RuntimeUI.CreatePanel(info, "Portrait", Theme.PortraitFrameColor, Theme.PortraitFrameSprite);
        RuntimeUI.Anchor(portraitRt, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(260f, 260f));
        host.Portrait = portraitRt.GetComponent<Image>();
        host.Portrait.preserveAspect = true;

        host.InfoText = RuntimeUI.CreateText(info, "", 30f, TextAlignmentOptions.TopLeft);
        host.InfoText.name = "InfoText";
        RuntimeUI.Anchor(host.InfoText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(700f, 440f));
        host.InfoText.enableWordWrapping = true;

        host.StartButton = RuntimeUI.CreateButton(root, "Start Run", new Vector2(360f, 90f), Theme.ConfirmButtonColor, 40f, null, UISound.StartRun);
        RuntimeUI.Anchor((RectTransform)host.StartButton.transform, new Vector2(1f, 0f), new Vector2(-60f, 30f), new Vector2(360f, 90f));
        host.StartLabel = host.StartButton.GetComponentInChildren<TMP_Text>();
        host.StartLabel.enableAutoSizing = true;
        host.StartLabel.fontSizeMin = 18f;
        host.StartLabel.fontSizeMax = 40f;

        host.BackButton = RuntimeUI.CreateButton(root, "Main Menu", new Vector2(260f, 90f), Theme.CancelButtonColor, 36f, null, UISound.Back);
        RuntimeUI.Anchor((RectTransform)host.BackButton.transform, new Vector2(0f, 0f), new Vector2(60f, 30f), new Vector2(260f, 90f));

        EditorUtility.SetDirty(host);
        Finish(host.gameObject);
    }

    private static GameObject BuildCardPrefab(string name, Vector2 size, float fontSize, UISound sound)
    {
        var button = RuntimeUI.CreateButton(null, "Card", size, Theme.CardColor, fontSize, Theme.CardSprite, sound);
        button.name = name;
        var view = button.gameObject.AddComponent<CardView>();
        view.Button = button;
        view.Background = button.GetComponent<Image>();
        view.Label = button.GetComponentInChildren<TMP_Text>();
        return button.gameObject;
    }

    // ---------- Recruitment (Game scene) ----------

    [MenuItem("Tools/UI/Recruitment/Build")]
    private static void BuildRecruitment() => Recruitment(false);

    [MenuItem("Tools/UI/Recruitment/Rebuild (overwrite)")]
    private static void RebuildRecruitment() => Recruitment(true);

    private static void Recruitment(bool overwrite)
    {
        var host = Object.FindFirstObjectByType<RecruitmentUI>(FindObjectsInactive.Include);
        var old = host != null ? host.transform.Find("RecruitmentCanvas") : null;
        if (!PrepareRebuild(old != null ? old.gameObject : null, "Recruitment UI", overwrite)) return;

        if (host == null)
        {
            host = new GameObject("RecruitmentUI").AddComponent<RecruitmentUI>();
            Undo.RegisterCreatedObjectUndo(host.gameObject, "Build Recruitment");
        }
        EnsureEventSystem();

        host.ReplaceCardPrefab = EnsurePrefab<CardView>("ReplaceCard", overwrite, () => BuildCardPrefab("ReplaceCard", new Vector2(300f, 300f), 34f, UISound.Select));
        host.CardColor = Theme.CardColor;
        host.CardSelectedColor = Theme.CardSelectedColor;
        host.TextColor = Theme.TextColor;
        host.WarningTextColor = Theme.WarningTextColor;

        var canvas = RuntimeUI.CreateCanvas("RecruitmentCanvas", 50);
        canvas.transform.SetParent(host.transform, false);
        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Build Recruitment");
        host.Panel = canvas.gameObject;

        var dim = RuntimeUI.CreatePanel(canvas.transform, "Dim", Theme.DimmerColor);
        RuntimeUI.Stretch(dim);
        var panel = RuntimeUI.CreatePanel(dim, "Panel", Theme.PanelSprite != null ? Color.white : Theme.PanelColor, Theme.PanelSprite);
        RuntimeUI.Stretch(panel);

        host.TitleText = RuntimeUI.CreateText(panel, "", 50f, TextAlignmentOptions.Center);
        host.TitleText.name = "Title";
        RuntimeUI.Anchor(host.TitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(1300f, 80f));

        host.MessageText = RuntimeUI.CreateText(panel, "", 28f, TextAlignmentOptions.Center, Theme.WarningTextColor);
        host.MessageText.name = "Message";
        RuntimeUI.Anchor(host.MessageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1300f, 40f));

        // Offer view
        var offer = RuntimeUI.CreatePanel(panel, "OfferView", Color.clear);
        offer.GetComponent<Image>().raycastTarget = false;
        RuntimeUI.Stretch(offer);
        host.OfferView = offer.gameObject;

        var portraitRt = RuntimeUI.CreatePanel(offer, "Portrait", Theme.PortraitFrameColor, Theme.PortraitFrameSprite);
        RuntimeUI.Anchor(portraitRt, new Vector2(0f, 1f), new Vector2(60f, -130f), new Vector2(380f, 380f));
        host.Portrait = portraitRt.GetComponent<Image>();
        host.Portrait.preserveAspect = true;

        host.InfoText = RuntimeUI.CreateText(offer, "", 30f, TextAlignmentOptions.TopLeft);
        host.InfoText.name = "InfoText";
        RuntimeUI.Anchor(host.InfoText.rectTransform, new Vector2(1f, 1f), new Vector2(-60f, -130f), new Vector2(800f, 520f));
        host.InfoText.enableWordWrapping = true;

        host.RecruitButton = BottomButton(offer, "Recruit", new Vector2(320f, 80f), -200f, Theme.ConfirmButtonColor, 38f, UISound.None);
        host.RecruitLabel = host.RecruitButton.GetComponentInChildren<TMP_Text>();
        host.LeaveButton = BottomButton(offer, "Leave", new Vector2(320f, 80f), 200f, Theme.CancelButtonColor, 38f, UISound.Back);

        // Replace view
        var replace = RuntimeUI.CreatePanel(panel, "ReplaceView", Color.clear);
        replace.GetComponent<Image>().raycastTarget = false;
        RuntimeUI.Stretch(replace);
        host.ReplaceView = replace.gameObject;

        var prompt = RuntimeUI.CreateText(replace, "Your party is full. Choose who to replace:", 34f, TextAlignmentOptions.Center);
        prompt.name = "Prompt";
        RuntimeUI.Anchor(prompt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1300f, 60f));

        var list = RuntimeUI.CreatePanel(replace, "PartyList", Color.clear);
        list.GetComponent<Image>().raycastTarget = false;
        RuntimeUI.Anchor(list, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1300f, 360f));
        list.pivot = new Vector2(0.5f, 0.5f);
        var layout = list.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 20f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        host.ReplaceList = list;

        host.ConfirmButton = BottomButton(replace, "Confirm Replace", new Vector2(420f, 80f), -240f, Theme.ConfirmButtonColor, 36f, UISound.None);
        host.BackButton = BottomButton(replace, "Back", new Vector2(320f, 80f), 240f, Theme.CancelButtonColor, 36f, UISound.Back);

        replace.gameObject.SetActive(false);
        canvas.gameObject.SetActive(false);

        var rooms = Object.FindFirstObjectByType<RoomSystem>(FindObjectsInactive.Include);
        if (rooms != null)
        {
            rooms.Recruitment = host;
            EditorUtility.SetDirty(rooms);
        }
        EditorUtility.SetDirty(host);
        Finish(host.gameObject);
    }

    private static Button BottomButton(RectTransform parent, string label, Vector2 size, float x, Color color, float fontSize, UISound sound)
    {
        var button = RuntimeUI.CreateButton(parent, label, size, color, fontSize, null, sound);
        var rt = (RectTransform)button.transform;
        RuntimeUI.Anchor(rt, new Vector2(0.5f, 0f), new Vector2(x, 30f), size);
        rt.pivot = new Vector2(0.5f, 0f);
        return button;
    }

    // ---------- Party panel (persistent prefab in Resources) ----------

    private const string ResourcesUIDir = "Assets/MyAssets/Resources/UI";

    [MenuItem("Tools/UI/Party Panel/Build")]
    private static void BuildPartyPanel() => PartyPanelPrefab(false);

    [MenuItem("Tools/UI/Party Panel/Rebuild (overwrite)")]
    private static void RebuildPartyPanel() => PartyPanelPrefab(true);

    private static void PartyPanelPrefab(bool overwrite)
    {
        string path = ResourcesUIDir + "/PartyPanel.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            if (!overwrite)
            {
                EditorUtility.DisplayDialog("UI Builder", "The Party panel prefab already exists, so it was left untouched.\nUse Rebuild (overwrite) to replace it.", "OK");
                Selection.activeObject = existing;
                return;
            }
            if (!EditorUtility.DisplayDialog("Rebuild Party Panel", "This overwrites the Party panel, card and item prefabs and any edits you made to them. Continue?", "Rebuild", "Cancel"))
                return;
        }

        var card = EnsurePrefab<PartyCardView>("PartyCard", overwrite, BuildPartyCard);
        var item = EnsurePrefab<PartyItemCellView>("PartyItemCell", overwrite, BuildPartyItemCell);
        var saved = EnsurePrefab<PartyPanel>("PartyPanel", true, () => BuildPartyPanelRoot(card, item), ResourcesUIDir);
        AssetDatabase.SaveAssets();
        Selection.activeObject = saved.gameObject;
    }

    private static GameObject BuildPartyPanelRoot(PartyCardView card, PartyItemCellView item)
    {
        var root = new GameObject("PartyPanel");
        var view = root.AddComponent<PartyPanel>();
        view.CardPrefab = card;
        view.ItemCellPrefab = item;
        view.Key = Theme.PartyPanelKey;
        view.ButtonGap = Theme.PartyButtonGap;
        view.CardPadding = Theme.PartyCardPadding;
        view.CardSpacing = Theme.PartyCardSpacing;
        view.PanelMargin = Theme.PartyPanelMargin;
        view.NameSize = Theme.PartyNameSize;
        view.StatSize = Theme.PartyStatSize;
        view.TextColor = Theme.TextColor;
        view.DeadTextColor = Theme.PartyDeadTextColor;
        view.CardColor = Theme.PartyCardColor;
        view.DeadCardColor = Theme.PartyDeadCardColor;
        view.FallenPortraitColor = Theme.PickerFallenColor;
        view.GainColor = Theme.PartyGainColor;
        view.LossColor = Theme.PartyLossColor;

        // Button canvas
        var buttonCanvas = RuntimeUI.CreateCanvas("PartyButtonCanvas", 46);
        buttonCanvas.transform.SetParent(root.transform, false);
        view.ButtonRoot = buttonCanvas.gameObject;
        view.OpenButton = RuntimeUI.CreateButton(buttonCanvas.transform, Theme.PartyButtonLabel, Theme.PartyButtonSize,
            Theme.PartyButtonColor, Theme.PartyButtonFontSize, Theme.PartyButtonSprite, UISound.Click);
        view.ButtonRect = (RectTransform)view.OpenButton.transform;
        RuntimeUI.Anchor(view.ButtonRect, new Vector2(0f, 1f), Theme.PartyButtonOffset, Theme.PartyButtonSize);

        // Panel canvas
        var panelCanvas = RuntimeUI.CreateCanvas("PartyPanelCanvas", 47);
        panelCanvas.transform.SetParent(root.transform, false);
        view.PanelRoot = panelCanvas.gameObject;

        // Full-screen catcher behind the panel: clicking it closes the panel
        var outside = RuntimeUI.CreatePanel(panelCanvas.transform, "Outside", Theme.PartyOutsideColor);
        RuntimeUI.Stretch(outside);
        view.OutsideButton = outside.gameObject.AddComponent<Button>();
        view.OutsideButton.transition = Selectable.Transition.None;

        float margin = Theme.PartyPanelMargin;
        var panel = RuntimeUI.CreatePanel(outside, "Panel", Theme.PartyPanelColor, Theme.PartyPanelSprite);
        panel.anchorMin = new Vector2(0f, 0f);
        panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 0.5f);
        panel.sizeDelta = new Vector2(Theme.PartyPanelWidth, -margin * 2f);
        panel.anchoredPosition = new Vector2(margin, 0f);
        // Swallow clicks on the panel itself so they don't count as "outside"
        panel.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        view.Panel = panel;

        var cards = RuntimeUI.CreatePanel(panel, "Cards", Color.clear);
        RuntimeUI.Stretch(cards);
        cards.GetComponent<Image>().raycastTarget = false;
        var layout = cards.gameObject.AddComponent<VerticalLayoutGroup>();
        int pad = (int)Theme.PartyCardPadding;
        layout.padding = new RectOffset(pad, pad, pad, pad);
        layout.spacing = Theme.PartyCardSpacing;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        view.CardList = cards;
        return root;
    }

    private static TMP_Text PartyText(RectTransform parent, string name, float size, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool autoSize, bool raycast)
    {
        var text = RuntimeUI.CreateText(parent, name, size, TextAlignmentOptions.TopLeft);
        text.name = name;
        text.raycastTarget = raycast; // reel texts need it for their hover tooltips
        text.richText = true;
        text.overflowMode = TextOverflowModes.Overflow;
        if (Theme.PartyFont != null) text.font = Theme.PartyFont;
        if (autoSize)
        {
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = Theme.PartyReelMinSize;
        }
        var rt = text.rectTransform;
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        return text;
    }

    private static GameObject BuildPartyCard()
    {
        float pad = Theme.PartyCardPadding;
        var frame = Theme.PartyCardSprite != null ? Theme.PartyCardSprite : Theme.CardSprite;
        var card = RuntimeUI.CreatePanel(null, "PartyCard", Theme.PartyCardColor, frame);
        var view = card.gameObject.AddComponent<PartyCardView>();
        view.Layout = card.gameObject.AddComponent<LayoutElement>();
        view.Background = card.GetComponent<Image>();

        var portraitRt = RuntimeUI.CreatePanel(card, "Portrait", Color.white);
        portraitRt.anchorMin = new Vector2(0f, 0f);
        portraitRt.anchorMax = new Vector2(0f, 1f);
        portraitRt.pivot = new Vector2(0f, 0.5f);
        portraitRt.anchoredPosition = new Vector2(pad, 0f);
        portraitRt.sizeDelta = new Vector2(Theme.PartyPortraitWidth, -pad * 2f);
        view.Portrait = portraitRt.GetComponent<Image>();
        view.Portrait.type = Image.Type.Simple;
        view.Portrait.preserveAspect = Theme.PickerPortraitPreserveAspect;
        view.Portrait.raycastTarget = false;

        float left = pad * 2f + Theme.PartyPortraitWidth;

        // HP and weapon on a strip across the bottom of the portrait
        var strip = RuntimeUI.CreatePanel(portraitRt, "InfoStrip", Theme.PickerLabelStripColor);
        strip.anchorMin = Vector2.zero;
        strip.anchorMax = new Vector2(1f, 0f);
        strip.pivot = new Vector2(0.5f, 0f);
        strip.offsetMin = Vector2.zero;
        strip.offsetMax = new Vector2(0f, Theme.PartyPortraitStripHeight);
        strip.GetComponent<Image>().raycastTarget = false;
        var stripText = RuntimeUI.CreateText(strip, "HP", Theme.PartyStatSize, TextAlignmentOptions.Center, Theme.TextColor);
        stripText.name = "StripText";
        stripText.richText = true;
        if (Theme.PartyFont != null) stripText.font = Theme.PartyFont;
        // Shrinks to fit rather than truncating, so HP and weapon are always fully visible
        stripText.enableAutoSizing = true;
        stripText.fontSizeMax = Theme.PartyStatSize;
        stripText.fontSizeMin = 8f;
        stripText.overflowMode = TextOverflowModes.Overflow;
        RuntimeUI.Stretch(stripText.rectTransform);
        stripText.rectTransform.offsetMin = new Vector2(4f, 2f);
        stripText.rectTransform.offsetMax = new Vector2(-4f, -2f);
        view.StripText = stripText;

        float headerHeight = Theme.PartyNameSize + Theme.PartyStatSize + 16f;
        float cardWidth = Theme.PartyPanelWidth - pad * 2f;
        float rightWidth = cardWidth - left - pad;
        const float gap = 6f;
        float icon = Theme.PartyItemIconSize;
        float itemsWidth = icon * 3f + gap * 2f;
        float reelWidth = (rightWidth - itemsWidth - pad) / 2f;
        float top = -pad - headerHeight;

        view.Header = PartyText(card, "Header", Theme.PartyStatSize, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(left, top), new Vector2(-pad, -pad), false, false);
        // Elements, modifiers and items: three columns under the header
        view.Elements = PartyText(card, "Elements", Theme.PartyReelSize, new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(left, pad), new Vector2(left + reelWidth, top), true, true);
        view.Modifiers = PartyText(card, "Modifiers", Theme.PartyReelSize, new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(left + reelWidth, pad), new Vector2(left + reelWidth * 2f, top), true, true);

        // Items: icon-only 3x3 grid (names and details come from tooltips)
        var list = RuntimeUI.CreatePanel(card, "Items", Color.clear);
        list.anchorMin = new Vector2(0f, 0f);
        list.anchorMax = new Vector2(0f, 1f);
        list.pivot = new Vector2(0f, 1f);
        list.offsetMin = new Vector2(left + rightWidth - itemsWidth, pad);
        list.offsetMax = new Vector2(left + rightWidth, top);
        list.GetComponent<Image>().raycastTarget = false;
        var grid = list.gameObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.spacing = new Vector2(gap, gap);
        grid.cellSize = new Vector2(icon, icon);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.childAlignment = TextAnchor.UpperLeft;
        view.ItemsGrid = list;
        return card.gameObject;
    }

    private static GameObject BuildPartyItemCell()
    {
        float size = Theme.PartyItemIconSize;
        var holder = RuntimeUI.CreatePanel(null, "PartyItemCell", Color.white);
        holder.sizeDelta = new Vector2(size, size);
        var view = holder.gameObject.AddComponent<PartyItemCellView>();
        view.Frame = holder.GetComponent<Image>();

        var icon = RuntimeUI.CreatePanel(holder, "Icon", Color.white);
        RuntimeUI.Stretch(icon);
        icon.offsetMin = new Vector2(3f, 3f);
        icon.offsetMax = new Vector2(-3f, -3f);
        view.Icon = icon.GetComponent<Image>();
        view.Icon.preserveAspect = true;
        view.Icon.raycastTarget = false;

        view.Letter = RuntimeUI.CreateText(icon, "A", size * 0.5f, TextAlignmentOptions.Center);
        view.Letter.name = "Letter";
        RuntimeUI.Stretch(view.Letter.rectTransform);

        view.Count = RuntimeUI.CreateText(holder, "x2", size * 0.4f, TextAlignmentOptions.BottomRight);
        view.Count.name = "Count";
        RuntimeUI.Stretch(view.Count.rectTransform);
        view.Count.rectTransform.offsetMax = new Vector2(-2f, 0f);
        view.Count.fontStyle = FontStyles.Bold;
        return holder.gameObject;
    }

    // ---------- Reward target picker (Game scene) ----------

    [MenuItem("Tools/UI/Reward Target Picker/Build")]
    private static void BuildPicker() => Picker(false);

    [MenuItem("Tools/UI/Reward Target Picker/Rebuild (overwrite)")]
    private static void RebuildPicker() => Picker(true);

    private static void Picker(bool overwrite)
    {
        var host = Object.FindFirstObjectByType<RewardTargetPicker>(FindObjectsInactive.Include);
        var old = host != null ? host.transform.Find("RewardTargetCanvas") : null;
        if (!PrepareRebuild(old != null ? old.gameObject : null, "Reward Target Picker", overwrite)) return;

        if (host == null)
        {
            host = new GameObject("RewardTargetPicker").AddComponent<RewardTargetPicker>();
            Undo.RegisterCreatedObjectUndo(host.gameObject, "Build Reward Target Picker");
        }
        EnsureEventSystem();

        host.CardPrefab = EnsurePrefab<PickerCardView>("PickerCard", overwrite, BuildPickerCard);
        host.FallenColor = Theme.PickerFallenColor;
        host.EmptyPortraitColor = Theme.CardColor;

        var canvas = RuntimeUI.CreateCanvas("RewardTargetCanvas", 60);
        canvas.transform.SetParent(host.transform, false);
        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Build Reward Target Picker");
        host.Panel = canvas.gameObject;

        var dim = RuntimeUI.CreatePanel(canvas.transform, "Dim", Theme.PickerBackgroundColor, Theme.PickerBackgroundSprite);
        RuntimeUI.Stretch(dim);

        host.Title = RuntimeUI.CreateText(dim, "", Theme.PickerTitleSize, TextAlignmentOptions.Center);
        host.Title.name = "Title";
        RuntimeUI.Anchor(host.Title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1300f, 140f));

        var list = RuntimeUI.CreatePanel(dim, "PartyList", Color.clear);
        list.GetComponent<Image>().raycastTarget = false;
        RuntimeUI.Anchor(list, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700f, Theme.PickerCardSize.y + 40f));
        list.pivot = new Vector2(0.5f, 0.5f);
        var layout = list.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = Theme.PickerCardSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        host.List = list;

        host.BackButton = BottomButton(dim, "Back", new Vector2(320f, 80f), 0f, Theme.CancelButtonColor, 36f, UISound.Back);
        ((RectTransform)host.BackButton.transform).anchoredPosition = new Vector2(0f, 60f);

        canvas.gameObject.SetActive(false);
        EditorUtility.SetDirty(host);
        Finish(host.gameObject);
    }

    private static GameObject BuildPickerCard()
    {
        var frameSprite = Theme.PickerCardFrameSprite != null ? Theme.PickerCardFrameSprite : Theme.CardSprite;
        var button = RuntimeUI.CreateButton(null, "Picker", Theme.PickerCardSize, Theme.PickerCardColor, 34f, frameSprite, UISound.Select);
        button.name = "PickerCard";
        var view = button.gameObject.AddComponent<PickerCardView>();
        view.Button = button;
        Object.DestroyImmediate(button.GetComponentInChildren<TMP_Text>().gameObject); // default label, replaced below

        var portraitRt = RuntimeUI.CreatePanel(button.transform, "Portrait", Color.white);
        RuntimeUI.Stretch(portraitRt);
        view.Portrait = portraitRt.GetComponent<Image>();
        view.Portrait.type = Image.Type.Simple;
        view.Portrait.preserveAspect = Theme.PickerPortraitPreserveAspect;
        button.targetGraphic = view.Portrait;

        var strip = RuntimeUI.CreatePanel(button.transform, "LabelStrip", Theme.PickerLabelStripColor);
        strip.anchorMin = Vector2.zero;
        strip.anchorMax = new Vector2(1f, 0f);
        strip.pivot = new Vector2(0.5f, 0f);
        strip.offsetMin = Vector2.zero;
        strip.offsetMax = new Vector2(0f, Theme.PickerLabelStripHeight);
        strip.GetComponent<Image>().raycastTarget = false;

        view.Label = RuntimeUI.CreateText(strip, "Name", Theme.PickerNameSize, TextAlignmentOptions.Center, Theme.PickerNameColor);
        view.Label.name = "Label";
        RuntimeUI.Stretch(view.Label.rectTransform);
        return button.gameObject;
    }

    // ---------- Helpers ----------

    // Returns false if the build should stop. Create-only unless overwrite is confirmed.
    private static bool PrepareRebuild(GameObject existing, string what, bool overwrite)
    {
        if (existing == null) return true;
        if (!overwrite)
        {
            EditorUtility.DisplayDialog("UI Builder", $"{what} already exists in this scene, so it was left untouched.\nUse Rebuild (overwrite) to replace it.", "OK");
            Selection.activeGameObject = existing;
            return false;
        }
        if (!EditorUtility.DisplayDialog("Rebuild " + what, $"This deletes the existing {what} and any edits you made to it. Continue?", "Rebuild", "Cancel"))
            return false;
        Undo.DestroyObjectImmediate(existing);
        return true;
    }

    private static T EnsurePrefab<T>(string name, bool overwrite, System.Func<GameObject> build, string dir = PrefabDir) where T : Component
    {
        string path = $"{dir}/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && !overwrite) return existing.GetComponent<T>();

        Directory.CreateDirectory(dir);
        var temp = build();
        var saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return saved.GetComponent<T>();
    }

    private static void EnsureEventSystem()
    {
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            Undo.RegisterCreatedObjectUndo(es.gameObject, "Create EventSystem");
        }
#if ENABLE_INPUT_SYSTEM
        var legacy = es.GetComponent<StandaloneInputModule>();
        if (legacy != null) Object.DestroyImmediate(legacy);
        if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
        if (es.GetComponent<BaseInputModule>() == null) es.gameObject.AddComponent<StandaloneInputModule>();
#endif
    }

    private static void Finish(GameObject built)
    {
        Selection.activeGameObject = built;
        EditorSceneManager.MarkSceneDirty(built.scene);
    }
}
