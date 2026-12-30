using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Main-menu Items screen. The panel, scroll area, section and cell prefabs are real objects edited in the
// editor; this fills them with the items from JournalCatalog and handles the toggling.
public class ItemsMenuView : MonoBehaviour
{
    [Tooltip("Full-screen panel; shown by Open(), hidden on start")]
    public GameObject Panel;
    public Button CloseButton;
    [Tooltip("Sections are created under this")]
    public RectTransform Content;
    public ItemsSectionView SectionPrefab;
    public ItemCellView CellPrefab;

    private readonly List<ItemCellView> cells = new List<ItemCellView>();
    private bool populated;

    private void Awake()
    {
        if (CloseButton != null) CloseButton.onClick.AddListener(Close);
        Panel.SetActive(false);
    }

    private void Update()
    {
        if (Panel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public void Open()
    {
        if (!populated) Populate();
        Panel.SetActive(true);
        foreach (var cell in cells) cell.Refresh();
    }

    private void Close() => Panel.SetActive(false);

    private void Populate()
    {
        populated = true;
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
        items.Sort((a, b) => a.Togglable != b.Togglable
            ? a.Togglable.CompareTo(b.Togglable)
            : string.Compare(a.ItemName, b.ItemName, StringComparison.Ordinal));
        var togglable = items.FindAll(i => i.Togglable);
        Color rarityColor = UITheme.Instance.GetRarityColor(rarity);

        var section = Instantiate(SectionPrefab, Content);
        section.name = rarity + "Section";
        section.Title.text = rarity.ToString();
        section.Title.color = rarityColor;

        var sectionCells = new List<ItemCellView>();
        foreach (var item in items)
        {
            var cell = Instantiate(CellPrefab, section.Grid);
            cell.name = item.name;
            cell.Setup(item, rarityColor);
            sectionCells.Add(cell);
            cells.Add(cell);
        }

        bool any = togglable.Count > 0;
        section.EnableAll.gameObject.SetActive(any);
        section.DisableAll.gameObject.SetActive(any);
        section.EnableAll.onClick.AddListener(() => SetSection(togglable, sectionCells, true));
        section.DisableAll.onClick.AddListener(() => SetSection(togglable, sectionCells, false));
    }

    private static void SetSection(List<UniqueItemSO> items, List<ItemCellView> sectionCells, bool enabled)
    {
        ItemToggles.SetAll(items, enabled);
        foreach (var cell in sectionCells) cell.Refresh();
    }
}
