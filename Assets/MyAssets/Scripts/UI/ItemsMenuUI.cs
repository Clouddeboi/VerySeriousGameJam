using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main-menu "Items" screen: one section per rarity, click an item to toggle whether it can appear in a run.
// Opened from MainMenuUI. Items come from JournalCatalog.
public class ItemsMenuUI : MonoBehaviour
{
    private static UITheme Theme => UITheme.Instance;

    private GameObject root;
    private RectTransform content;
    private readonly List<Action> refreshers = new List<Action>();

    private void Update()
    {
        if (root != null && root.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public void Open()
    {
        if (root == null) Build();
        root.SetActive(true);
        foreach (var refresh in refreshers) refresh();
    }

    private void Close() => root.SetActive(false);

    private void Build()
    {
        var canvas = RuntimeUI.CreateCanvas("ItemsMenuCanvas", 400);
        canvas.transform.SetParent(transform, false);
        root = canvas.gameObject;

        var dim = RuntimeUI.CreatePanel(canvas.transform, "Background", Color.black);
        RuntimeUI.Stretch(dim);

        var panel = RuntimeUI.CreatePanel(dim, "Panel", Color.clear);
        RuntimeUI.Stretch(panel);

        float topH = Theme.JournalTabHeight;
        var title = RuntimeUI.CreateText(panel, "Items", 44f, TextAlignmentOptions.MidlineLeft);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.offsetMin = new Vector2(30f, -topH - 20f);
        title.rectTransform.offsetMax = new Vector2(-120f, -20f);

        var close = RuntimeUI.CreateButton(panel, "X", new Vector2(80f, topH), Theme.CancelButtonColor, 30f);
        RuntimeUI.Anchor((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(80f, topH));
        close.onClick.AddListener(Close);

        var viewport = RuntimeUI.CreatePanel(panel, "Viewport", new Color(0f, 0f, 0f, 0.01f));
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(20f, 20f);
        viewport.offsetMax = new Vector2(-20f, -topH - 40f);
        viewport.gameObject.AddComponent<RectMask2D>();

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content = contentGo.GetComponent<RectTransform>();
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

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 40f;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        var catalog = JournalCatalog.Instance;
        if (catalog == null || catalog.Items == null) return;
        foreach (Rarity rarity in Enum.GetValues(typeof(Rarity))) BuildSection(rarity, catalog.Items);
    }

    private void BuildSection(Rarity rarity, UniqueItemSO[] all)
    {
        var items = new List<UniqueItemSO>();
        foreach (var item in all) if (item != null && item.Rarity == rarity) items.Add(item);
        if (items.Count == 0) return;

        // Always-on items first, then alphabetical
        items.Sort((a, b) => a.Togglable != b.Togglable ? a.Togglable.CompareTo(b.Togglable) : string.Compare(a.ItemName, b.ItemName, StringComparison.Ordinal));
        var togglable = items.FindAll(i => i.Togglable);
        Color rarityColor = Theme.GetRarityColor(rarity);

        var section = new GameObject(rarity + "Section", typeof(RectTransform), typeof(VerticalLayoutGroup));
        section.transform.SetParent(content, false);
        var v = section.GetComponent<VerticalLayoutGroup>();
        v.spacing = 10f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var header = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        header.transform.SetParent(section.transform, false);
        header.GetComponent<LayoutElement>().preferredHeight = 60f;
        var h = header.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 10f;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;

        var label = RuntimeUI.CreateText(header.transform, rarity.ToString(), 40f, TextAlignmentOptions.MidlineLeft, rarityColor);
        label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        if (togglable.Count > 0)
        {
            AddSectionButton(header.transform, "Enable all", () => SetSection(togglable, true));
            AddSectionButton(header.transform, "Disable all", () => SetSection(togglable, false));
        }

        var gridGo = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        gridGo.transform.SetParent(section.transform, false);
        var grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = Theme.ItemsCellSize;
        grid.spacing = new Vector2(16f, 16f);
        grid.childAlignment = TextAnchor.UpperLeft;
        gridGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        foreach (var item in items) BuildCell(gridGo.transform, item, rarityColor);
    }

    private void AddSectionButton(Transform parent, string text, Action onClick)
    {
        var button = RuntimeUI.CreateButton(parent, text, new Vector2(200f, 50f), Theme.JournalTabColor, 26f);
        button.gameObject.AddComponent<LayoutElement>().preferredWidth = 200f;
        button.onClick.AddListener(() => onClick());
    }

    private void SetSection(List<UniqueItemSO> items, bool enabled)
    {
        ItemToggles.SetAll(items, enabled);
        foreach (var refresh in refreshers) refresh();
    }

    private void BuildCell(Transform parent, UniqueItemSO item, Color rarityColor)
    {
        float border = Theme.ItemsBorderThickness;

        var cell = RuntimeUI.CreatePanel(parent, item.name, rarityColor);
        var inner = RuntimeUI.CreatePanel(cell, "Inner", Theme.ItemsCellBackground);
        RuntimeUI.Stretch(inner);
        inner.offsetMin = new Vector2(border, border);
        inner.offsetMax = new Vector2(-border, -border);
        inner.GetComponent<Image>().raycastTarget = false;

        var icon = RuntimeUI.CreatePanel(inner, "Icon", Color.white);
        RuntimeUI.Stretch(icon);
        icon.offsetMin = new Vector2(6f, 6f);
        icon.offsetMax = new Vector2(-6f, -6f);
        var iconImage = icon.GetComponent<Image>();
        iconImage.sprite = item.Icon;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        if (item.Icon == null)
        {
            iconImage.color = Color.clear;
            var name = RuntimeUI.CreateText(inner, item.ItemName, 18f, TextAlignmentOptions.Center);
            RuntimeUI.Stretch(name.rectTransform);
        }

        TooltipTarget.Attach(cell.gameObject, item.BuildTooltip);
        if (!item.Togglable) return;

        var box = RuntimeUI.CreatePanel(cell, "Checkbox", Theme.ItemsCheckboxColor);
        RuntimeUI.Anchor(box, Vector2.one, new Vector2(-2f, -2f), new Vector2(Theme.ItemsCheckboxSize, Theme.ItemsCheckboxSize));
        box.GetComponent<Image>().raycastTarget = false;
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

        Action refresh = () =>
        {
            bool on = ItemToggles.IsEnabled(item);
            check.gameObject.SetActive(on);
            if (item.Icon != null) iconImage.color = on ? Color.white : Theme.ItemsOffTint;
            inner.GetComponent<Image>().color = on ? Theme.ItemsCellBackground : Theme.ItemsCellBackground * Theme.ItemsOffTint;
            cell.GetComponent<Image>().color = on ? rarityColor : rarityColor * Theme.ItemsOffTint;
        };
        refreshers.Add(refresh);
        refresh();

        var button = cell.gameObject.AddComponent<Button>();
        button.targetGraphic = cell.GetComponent<Image>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() =>
        {
            ItemToggles.Set(item, !ItemToggles.IsEnabled(item));
            refresh();
        });
    }
}
