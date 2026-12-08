using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Top-left "Party" button and the panel of party member cards.
// Created automatically at startup, so no scene setup is needed. It only needs to be a
// MonoBehaviour for the hotkeys and the cheap refresh while the panel is open.
public class PartyPanel : MonoBehaviour
{
    private const float RefreshInterval = 0.2f;

    private static UITheme Theme => UITheme.Instance;

    private GameObject buttonRoot;
    private GameObject panelRoot;
    private RectTransform panel;
    private RectTransform cardList;
    private SlotMachineSystem slots;
    private GoldDisplayUI gold;
    private RectTransform buttonRect;
    private Canvas buttonCanvas;
    private string lastSignature;
    private float nextRefresh;
    private readonly HashSet<Character> warnedMissingPortrait = new HashSet<Character>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<PartyPanel>() != null) return;
        var go = new GameObject("PartyPanel");
        DontDestroyOnLoad(go);
        go.AddComponent<PartyPanel>();
    }

    private static bool PartyExists =>
        PartyManager.Instance != null && PartyManager.Instance.ActiveMembers.Count > 0;

    private bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    private void Update()
    {
        bool exists = PartyExists;
        if (exists && buttonRoot == null) BuildButton();
        if (buttonRoot != null && buttonRoot.activeSelf != exists) buttonRoot.SetActive(exists);
        if (exists && buttonRect != null) PlaceButton();

        if (!exists)
        {
            if (IsOpen) Close();
            return;
        }

        if (Input.GetKeyDown(Theme.PartyPanelKey)) Toggle();
        else if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();

        if (IsOpen && Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + RefreshInterval;
            Refresh(false);
        }
    }

    private void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    private void Open()
    {
        if (panelRoot == null) BuildPanel();
        panelRoot.SetActive(true);
        Refresh(true);
    }

    private void Close()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    // ---------- Cards ----------

    // Rebuilds the cards only when something shown on them changed
    private void Refresh(bool force)
    {
        var members = PartyManager.Instance.ActiveMembers;
        var cards = new List<CardData>(members.Count);
        var signature = new StringBuilder();
        foreach (var m in members)
        {
            if (m == null) continue;
            var card = Describe(m);
            cards.Add(card);
            signature.Append(card.Signature).Append('|');
        }

        string sig = signature.ToString();
        if (!force && sig == lastSignature) return;
        lastSignature = sig;

        foreach (Transform child in cardList) Destroy(child.gameObject);

        Canvas.ForceUpdateCanvases();
        float available = panel.rect.height - Theme.PartyCardPadding * 2f;
        if (available <= 1f) available = 1080f - Theme.PartyPanelMargin * 3f - Theme.PartyButtonSize.y;
        float cardHeight = (available - Theme.PartyCardSpacing * (PartyManager.MaxPartySize - 1)) / PartyManager.MaxPartySize;

        foreach (var card in cards) BuildCard(card, cardHeight);
    }

    private class CardData
    {
        public Character Character;
        public bool Dead;
        public string Header, PortraitText, Elements, Modifiers, ElementTable, ModifierTable;
        public List<KeyValuePair<UniqueItemSO, int>> Items = new List<KeyValuePair<UniqueItemSO, int>>();
        public string Signature;
    }

    private CardData Describe(PartyMember member)
    {
        var c = member.Data;
        var state = RunState.Current.GetCharacter(c);
        bool dead = member.Health.IsDead;
        slots ??= FindFirstObjectByType<SlotMachineSystem>();

        var data = new CardData { Character = c, Dead = dead };
        string role = c.Role != null ? c.Role.RoleName : "-";
        string dim = dead ? ColorUtility.ToHtmlStringRGB(Theme.PartyDeadTextColor) : ColorUtility.ToHtmlStringRGB(Theme.TextColor);

        data.Header = $"<color=#{dim}><b><size={Theme.PartyNameSize:0}>{c.CharacterName}</size></b>  <size={Theme.PartyStatSize:0}>{role}{(dead ? "  <color=#E05050>FALLEN</color>" : "")}</size>\n" +
                      $"<size={Theme.PartyStatSize:0}>Damage x{ItemEffects.DamageMultiplier(c):0.##}   Heal x{c.HealMultiplier:0.##}   Defense {ItemEffects.Defense(c) * 100f:0.#}%</size></color>";

        var weaponLock = c.WeaponLock != null ? c.WeaponLock : state?.LockedWeapon;
        var elementTable = new StringBuilder();
        var modifierTable = new StringBuilder();
        string weapons = weaponLock != null
            ? $"{weaponLock.DisplayName} (Locked)"
            : ReelText(c.WeaponReelConfig != null ? c.WeaponReelConfig : slots?.DefaultWeaponConfig, state?.WeaponWeights, "   ");
        string elements = state?.LockedElement != null
            ? $"{state.LockedElement.DisplayName} (Locked)"
            : ReelText(c.ElementReelConfig != null ? c.ElementReelConfig : slots?.DefaultElementConfig, state?.ElementWeights, "\n", elementTable);
        string modifiers = state?.LockedModifier != null
            ? $"{state.LockedModifier.DisplayName} (Locked)"
            : ReelText(c.ModifierReelConfig != null ? c.ModifierReelConfig : slots?.DefaultModifierConfig, state?.ModifierWeights, "\n", modifierTable);
        data.ElementTable = elementTable.ToString();
        data.ModifierTable = modifierTable.ToString();

        data.PortraitText = $"<b>HP {member.Health.CurrentHP}/{member.Health.MaxHP}</b>\n{weapons}";
        data.Elements = $"<color=#{dim}><b>Elements</b>\n{elements}</color>";
        data.Modifiers = $"<color=#{dim}><b>Modifiers</b>\n{modifiers}</color>";

        foreach (var item in ItemEffects.ItemsOf(c))
        {
            if (item == null) continue;
            int index = data.Items.FindIndex(p => p.Key == item);
            if (index >= 0) data.Items[index] = new KeyValuePair<UniqueItemSO, int>(item, data.Items[index].Value + 1);
            else data.Items.Add(new KeyValuePair<UniqueItemSO, int>(item, 1));
        }

        var sig = new StringBuilder(data.Header).Append(data.PortraitText).Append(data.Elements).Append(data.Modifiers);
        foreach (var p in data.Items) sig.Append(p.Key.GetInstanceID()).Append('x').Append(p.Value).Append(',');
        data.Signature = sig.ToString();
        return data;
    }

    private static string ReelText(WeaponReelConfig cfg, float[] saved, string sep, StringBuilder table = null)
        => cfg == null ? "-" : ReelText(cfg.Entries, saved, s => s != null ? s.DisplayName : "?", sep, table);

    private static string ReelText(ElementReelConfig cfg, float[] saved, string sep, StringBuilder table = null)
        => cfg == null ? "-" : ReelText(cfg.Entries, saved, s => s != null ? s.DisplayName : "?", sep, table);

    private static string ReelText(ModifierReelConfig cfg, float[] saved, string sep, StringBuilder table = null)
        => cfg == null ? "-" : ReelText(cfg.Entries, saved, s => s != null ? s.DisplayName : "?", sep, table);

    // table (optional) receives "Name base +X%" lines: the starting weight and the change gained during the run
    private static string ReelText<T>(WeightedEntry<T>[] entries, float[] saved, Func<T, string> name, string sep, StringBuilder table = null)
    {
        if (entries == null || entries.Length == 0) return "-";
        var reel = new Reel<T>(entries);
        reel.ApplyWeights(saved);
        float total = reel.TotalWeight;
        if (total <= 0f) return "-";

        var sb = new StringBuilder();
        for (int i = 0; i < reel.Count; i++)
        {
            float w = reel.WeightAt(i);
            float b = reel.BaseWeightAt(i);
            if (table != null && (w > 0f || b > 0f))
            {
                if (table.Length > 0) table.Append('\n');
                table.Append($"{name(reel.SymbolAt(i))} {b:0.##}");
                if (!Mathf.Approximately(w, b))
                {
                    string delta = $"{w - b:+0.##;-0.##}%";
                    var c = w > b ? Theme.PartyGainColor : Theme.PartyLossColor;
                    table.Append($" <color=#{ColorUtility.ToHtmlStringRGB(c)}>{delta}</color>");
                }
            }
            if (w <= 0f) continue;
            if (sb.Length > 0) sb.Append(sep);
            sb.Append($"{name(reel.SymbolAt(i))} {w / total * 100f:0}%");
        }
        return sb.Length > 0 ? sb.ToString() : "-";
    }

    private static void AddText(RectTransform parent, string content, float size, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool autoSize = false, Func<TooltipData> tooltip = null)
    {
        var text = RuntimeUI.CreateText(parent, content, size, TextAlignmentOptions.TopLeft);
        // TMP text does not raycast, so hover needs the text itself to, tooltip texts opt in
        if (tooltip != null)
        {
            text.raycastTarget = true;
            TooltipTarget.Attach(text.gameObject, tooltip);
        }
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
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    private static TooltipData ReelTip(string title, string table) => new TooltipData
    {
        Title = title,
        Description = string.IsNullOrEmpty(table) ? "No weights" : table,
        Values = "Starting weight, then change from rewards/items"
    };

    private void BuildCard(CardData data, float height)
    {
        float pad = Theme.PartyCardPadding;
        var frame = Theme.PartyCardSprite != null ? Theme.PartyCardSprite : Theme.CardSprite;
        var card = RuntimeUI.CreatePanel(cardList, data.Character.CharacterName + "Card",
            data.Dead ? Theme.PartyDeadCardColor : Theme.PartyCardColor, frame);
        card.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        // Portrait (reuses the reward card portrait; no fallback to the battle sprite)
        var sprite = data.Character.RewardCardPortrait;
        if (sprite == null && warnedMissingPortrait.Add(data.Character))
            Debug.LogWarning($"[PartyPanel] {data.Character.CharacterName} has no RewardCardPortrait assigned.");

        var portraitRt = RuntimeUI.CreatePanel(card, "Portrait", data.Dead ? Theme.PickerFallenColor : (sprite != null ? Color.white : Theme.CardColor));
        portraitRt.anchorMin = new Vector2(0f, 0f);
        portraitRt.anchorMax = new Vector2(0f, 1f);
        portraitRt.pivot = new Vector2(0f, 0.5f);
        portraitRt.anchoredPosition = new Vector2(pad, 0f);
        portraitRt.sizeDelta = new Vector2(Theme.PartyPortraitWidth, -pad * 2f);
        var portrait = portraitRt.GetComponent<Image>();
        portrait.sprite = sprite;
        portrait.type = Image.Type.Simple;
        portrait.preserveAspect = Theme.PickerPortraitPreserveAspect;
        portrait.raycastTarget = false;

        float left = pad * 2f + Theme.PartyPortraitWidth;

        // HP and weapon on a strip across the bottom of the portrait
        var strip = RuntimeUI.CreatePanel(portraitRt, "InfoStrip", Theme.PickerLabelStripColor);
        strip.anchorMin = Vector2.zero;
        strip.anchorMax = new Vector2(1f, 0f);
        strip.pivot = new Vector2(0.5f, 0f);
        strip.offsetMin = Vector2.zero;
        strip.offsetMax = new Vector2(0f, Theme.PartyPortraitStripHeight);
        strip.GetComponent<Image>().raycastTarget = false;
        var stripText = RuntimeUI.CreateText(strip, data.PortraitText, Theme.PartyStatSize, TextAlignmentOptions.Center, data.Dead ? Theme.PartyDeadTextColor : Theme.TextColor);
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

        float headerHeight = Theme.PartyNameSize + Theme.PartyStatSize + 16f;
        float cardWidth = Theme.PartyPanelWidth - Theme.PartyCardPadding * 2f;
        float rightWidth = cardWidth - left - pad;
        const float gap = 6f;
        float icon = Theme.PartyItemIconSize;
        float itemsWidth = icon * 3f + gap * 2f;
        float reelWidth = (rightWidth - itemsWidth - pad) / 2f;
        float top = -pad - headerHeight;

        AddText(card, data.Header, Theme.PartyStatSize, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(left, top), new Vector2(-pad, -pad));
        // Elements, modifiers and items: three columns under the header
        AddText(card, data.Elements, Theme.PartyReelSize, new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(left, pad), new Vector2(left + reelWidth, top), true, () => ReelTip("Element Weights", data.ElementTable));
        AddText(card, data.Modifiers, Theme.PartyReelSize, new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(left + reelWidth, pad), new Vector2(left + reelWidth * 2f, top), true, () => ReelTip("Modifier Weights", data.ModifierTable));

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

        foreach (var pair in data.Items) BuildItemCell(list, pair.Key, pair.Value);
    }

    // One grid entry: rarity-framed icon with its stack count
    private void BuildItemCell(RectTransform grid, UniqueItemSO item, int count)
    {
        float size = Theme.PartyItemIconSize;
        var holder = RuntimeUI.CreatePanel(grid, "Item_" + item.ItemName, Theme.GetRarityColor(item.Rarity));
        TooltipTarget.Attach(holder.gameObject, () => new TooltipData
        {
            Title = item.ItemName,
            Icon = item.Icon,
            TitleColor = Theme.GetRarityColor(item.Rarity),
            Description = item.EffectDescription
        });

        var icon = RuntimeUI.CreatePanel(holder, "Icon", item.Icon != null ? Color.white : new Color(0.1f, 0.1f, 0.1f, 1f));
        RuntimeUI.Stretch(icon);
        icon.offsetMin = new Vector2(3f, 3f);
        icon.offsetMax = new Vector2(-3f, -3f);
        var image = icon.GetComponent<Image>();
        image.sprite = item.Icon;
        image.preserveAspect = true;
        image.raycastTarget = false;

        if (item.Icon == null)
        {
            var letter = RuntimeUI.CreateText(icon, item.ItemName.Substring(0, 1), size * 0.5f, TextAlignmentOptions.Center);
            RuntimeUI.Stretch(letter.rectTransform);
        }

        if (count > 1)
        {
            var label = RuntimeUI.CreateText(holder, $"x{count}", size * 0.4f, TextAlignmentOptions.BottomRight);
            RuntimeUI.Stretch(label.rectTransform);
            label.rectTransform.offsetMax = new Vector2(-2f, 0f);
            label.fontStyle = FontStyles.Bold;
        }
    }

    // ---------- Build ----------

    private void BuildButton()
    {
        RuntimeUI.EnsureEventSystem();
        var canvas = RuntimeUI.CreateCanvas("PartyButtonCanvas", 46);
        canvas.transform.SetParent(transform, false);
        buttonRoot = canvas.gameObject;

        var button = RuntimeUI.CreateButton(canvas.transform, Theme.PartyButtonLabel, Theme.PartyButtonSize,
            Theme.PartyButtonColor, Theme.PartyButtonFontSize, Theme.PartyButtonSprite, UISound.Click);
        var rt = button.GetComponent<RectTransform>();
        RuntimeUI.Anchor(rt, new Vector2(0f, 1f), Theme.PartyButtonOffset, Theme.PartyButtonSize);
        button.onClick.AddListener(Toggle);
        buttonRect = rt;
        buttonCanvas = canvas;
    }

    // Sits directly under the gold counter; falls back to the theme offset if there isn't one
    private void PlaceButton()
    {
        if (gold == null) gold = FindFirstObjectByType<GoldDisplayUI>();
        RectTransform target = null;
        if (gold != null)
            target = gold.GetComponent<RectTransform>() ?? (gold.GoldText != null ? gold.GoldText.rectTransform : null);
        if (target == null) { buttonRect.anchoredPosition = Theme.PartyButtonOffset; return; }

        var corners = new Vector3[4];
        target.GetWorldCorners(corners); // 0 = bottom-left
        var targetCanvas = target.GetComponentInParent<Canvas>();
        Camera cam = targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? targetCanvas.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);

        var canvasRt = (RectTransform)buttonCanvas.transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, null, out var local)) return;
        var rect = canvasRt.rect;
        buttonRect.anchoredPosition = new Vector2(local.x - rect.xMin, local.y - rect.yMax - Theme.PartyButtonGap);
    }

    private void BuildPanel()
    {
        var canvas = RuntimeUI.CreateCanvas("PartyPanelCanvas", 47);
        canvas.transform.SetParent(transform, false);
        panelRoot = canvas.gameObject;

        // Full-screen catcher behind the panel: clicking it closes the panel
        var outside = RuntimeUI.CreatePanel(canvas.transform, "Outside", Theme.PartyOutsideColor);
        RuntimeUI.Stretch(outside);
        var closeButton = outside.gameObject.AddComponent<Button>();
        closeButton.transition = Selectable.Transition.None;
        closeButton.onClick.AddListener(Close);

        float margin = Theme.PartyPanelMargin;
        panel = RuntimeUI.CreatePanel(outside, "Panel", Theme.PartyPanelColor, Theme.PartyPanelSprite);
        panel.anchorMin = new Vector2(0f, 0f);
        panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 0.5f);
        panel.sizeDelta = new Vector2(Theme.PartyPanelWidth, -margin * 2f);
        panel.anchoredPosition = new Vector2(margin, 0f);
        // Swallow clicks on the panel itself so they don't count as "outside"
        panel.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

        cardList = RuntimeUI.CreatePanel(panel, "Cards", Color.clear);
        RuntimeUI.Stretch(cardList);
        cardList.GetComponent<Image>().raycastTarget = false;
        var layout = cardList.gameObject.AddComponent<VerticalLayoutGroup>();
        float pad = Theme.PartyCardPadding;
        layout.padding = new RectOffset((int)pad, (int)pad, (int)pad, (int)pad);
        layout.spacing = Theme.PartyCardSpacing;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }
}
