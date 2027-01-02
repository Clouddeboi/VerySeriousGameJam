using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Top-left "Party" button and the panel of party member cards. Persistent across scenes: a bootstrap
// instantiates the Resources/UI/PartyPanel prefab (built with Tools > UI > Party Panel > Build).
// Layout is all in the prefab; this fills the cards and handles the hotkeys and cheap refresh.
public class PartyPanel : MonoBehaviour
{
    private const float RefreshInterval = 0.2f;

    [Header("Scene references")]
    public GameObject ButtonRoot;
    public Button OpenButton;
    public RectTransform ButtonRect;
    public GameObject PanelRoot;
    public Button OutsideButton;
    public RectTransform Panel;
    public RectTransform CardList;
    public PartyCardView CardPrefab;
    public PartyItemCellView ItemCellPrefab;

    [Header("Behaviour")]
    public KeyCode Key = KeyCode.Tab;
    [Tooltip("Off: the button stays where you placed it in the prefab. On: it follows the gold counter")]
    public bool FollowGoldCounter = false;
    [Tooltip("Gap between the gold counter and the Party button (only used when Follow Gold Counter is on)")]
    public float ButtonGap = 10f;
    public float CardPadding = 10f;
    public float CardSpacing = 12f;
    public float PanelMargin = 20f;

    [Header("Card text and colours")]
    public float NameSize = 30f;
    public float StatSize = 22f;
    public Color TextColor = Color.white;
    public Color DeadTextColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    public Color CardColor = new Color(0.16f, 0.16f, 0.2f, 1f);
    public Color DeadCardColor = new Color(0.25f, 0.1f, 0.1f, 1f);
    public Color FallenPortraitColor = new Color(0.3f, 0.3f, 0.3f, 1f);
    public Color GainColor = new Color(0.35f, 0.85f, 0.4f, 1f);
    public Color LossColor = new Color(0.9f, 0.3f, 0.3f, 1f);

    [Header("Attack order badge (top-right of each portrait)")]
    public float BadgeSize = 44f;
    public float BadgeInset = 6f;
    public float BadgeFontSize = 28f;
    public Color BadgeColor = new Color(0f, 0f, 0f, 0.75f);
    public Color BadgeTextColor = Color.white;

    private bool dragging;

    private SlotMachineSystem slots;
    private GoldDisplayUI gold;
    private Canvas buttonCanvas;
    private string lastSignature;
    private float nextRefresh;
    private readonly HashSet<Character> warnedMissingPortrait = new HashSet<Character>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<PartyPanel>() != null) return;
        var prefab = Resources.Load<PartyPanel>("UI/PartyPanel");
        if (prefab == null)
        {
            Debug.LogWarning("[PartyPanel] Prefab missing. Run Tools > UI > Party Panel > Build.");
            return;
        }
        var instance = Instantiate(prefab);
        instance.name = "PartyPanel";
        DontDestroyOnLoad(instance.gameObject);
    }

    private static bool PartyExists =>
        PartyManager.Instance != null && PartyManager.Instance.ActiveMembers.Count > 0;

    private bool IsOpen => PanelRoot.activeSelf;

    private void Awake()
    {
        buttonCanvas = ButtonRoot.GetComponent<Canvas>();
        ButtonRoot.SetActive(false);
        PanelRoot.SetActive(false);
        OpenButton.onClick.AddListener(Toggle);
        OutsideButton.onClick.AddListener(Close);
    }

    private void Update()
    {
        bool exists = PartyExists;
        if (ButtonRoot.activeSelf != exists) ButtonRoot.SetActive(exists);
        if (exists && FollowGoldCounter) PlaceButton();

        if (!exists)
        {
            if (IsOpen) Close();
            return;
        }

        if (JournalUI.IsOpen) return;
        if (Input.GetKeyDown(Key)) Toggle();
        else if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();

        if (IsOpen && !dragging && Time.unscaledTime >= nextRefresh)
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
        PanelRoot.SetActive(true);
        Refresh(true);
    }

    private void Close()
    {
        dragging = false;
        PanelRoot.SetActive(false);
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

        foreach (Transform child in CardList) Destroy(child.gameObject);

        Canvas.ForceUpdateCanvases();
        float available = Panel.rect.height - CardPadding * 2f;
        if (available <= 1f) available = 1080f - PanelMargin * 3f - ButtonRect.sizeDelta.y;
        float cardHeight = (available - CardSpacing * (PartyManager.MaxPartySize - 1)) / PartyManager.MaxPartySize;

        int order = 0;
        foreach (var card in cards) BuildCard(card, cardHeight, order++);
    }

    private bool CanDrag => GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Map;

    // Drop position decides the new attack order; the party list itself is the order
    private void DropCard(int from, int to)
    {
        if (from != to) { PartyManager.Instance.MoveMember(from, to); AudioManager.Instance?.PlayPartyReorder(); }
        Refresh(true);
    }

    // Cards can be dragged up and down on the map to change the attack order
    private class CardDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public PartyPanel panel;
        public PartyCardView card;
        public int index;

        private RectTransform rt, list, placeholder;
        private float grab;
        private bool active;

        public void OnBeginDrag(PointerEventData e)
        {
            if (!panel.CanDrag) return;
            active = true;
            panel.dragging = true;
            rt = (RectTransform)transform;
            list = panel.CardList;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(list, e.position, e.pressEventCamera, out var p);
            grab = p.y - rt.localPosition.y;

            // Keeps the gap open in the list while the card follows the pointer
            var ph = new GameObject("DragPlaceholder", typeof(RectTransform), typeof(LayoutElement));
            ph.transform.SetParent(list, false);
            placeholder = (RectTransform)ph.transform;
            placeholder.GetComponent<LayoutElement>().preferredHeight = card.Layout.preferredHeight;
            placeholder.SetSiblingIndex(rt.GetSiblingIndex());
            card.Layout.ignoreLayout = true;
            rt.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!active) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(list, e.position, e.pressEventCamera, out var p);
            var pos = rt.localPosition;
            pos.y = p.y - grab;
            rt.localPosition = pos;

            int above = 0;
            foreach (RectTransform other in list)
                if (other != rt && other != placeholder && other.localPosition.y > pos.y) above++;
            placeholder.SetSiblingIndex(above);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!active) return;
            active = false;
            int to = placeholder.GetSiblingIndex();
            Destroy(placeholder.gameObject);
            card.Layout.ignoreLayout = false;
            panel.dragging = false;
            panel.DropCard(index, to);
        }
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
        string dim = dead ? ColorUtility.ToHtmlStringRGB(DeadTextColor) : ColorUtility.ToHtmlStringRGB(TextColor);

        data.Header = $"<color=#{dim}><b><size={NameSize:0}>{c.CharacterName}</size></b>  <size={StatSize:0}>{role}{(dead ? "  <color=#E05050>FALLEN</color>" : "")}</size>\n" +
                      $"<size={StatSize:0}>Damage x{ItemEffects.DamageMultiplier(c):0.##}   Heal x{c.HealMultiplier:0.##}   Defense {ItemEffects.Defense(c) * 100f:0.#}%</size></color>";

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

    private string ReelText(WeaponReelConfig cfg, float[] saved, string sep, StringBuilder table = null)
        => cfg == null ? "-" : ReelText(cfg.Entries, saved, s => s != null ? s.DisplayName : "?", sep, table);

    private string ReelText(ElementReelConfig cfg, float[] saved, string sep, StringBuilder table = null)
        => cfg == null ? "-" : ReelText(cfg.Entries, saved, s => s != null ? s.DisplayName : "?", sep, table);

    private string ReelText(ModifierReelConfig cfg, float[] saved, string sep, StringBuilder table = null)
        => cfg == null ? "-" : ReelText(cfg.Entries, saved, s => s != null ? s.DisplayName : "?", sep, table);

    // table (optional) receives "Name base +X%" lines: the starting weight and the change gained during the run
    private string ReelText<T>(WeightedEntry<T>[] entries, float[] saved, Func<T, string> name, string sep, StringBuilder table = null)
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
                    var c = w > b ? GainColor : LossColor;
                    table.Append($" <color=#{ColorUtility.ToHtmlStringRGB(c)}>{delta}</color>");
                }
            }
            if (w <= 0f) continue;
            if (sb.Length > 0) sb.Append(sep);
            sb.Append($"{name(reel.SymbolAt(i))} {w / total * 100f:0.#}%");
        }
        return sb.Length > 0 ? sb.ToString() : "-";
    }

    private static TooltipData ReelTip(string title, string table) => new TooltipData
    {
        Title = title,
        Description = string.IsNullOrEmpty(table) ? "No weights" : table,
        Values = "Starting weight, then change from rewards/items"
    };

    private void BuildCard(CardData data, float height, int order)
    {
        var card = Instantiate(CardPrefab, CardList);
        card.name = data.Character.CharacterName + "Card";
        var drag = card.gameObject.AddComponent<CardDrag>();
        drag.panel = this;
        drag.card = card;
        drag.index = order;
        card.Layout.preferredHeight = height;
        card.Background.color = data.Dead ? DeadCardColor : CardColor;

        // Portrait (reuses the reward card portrait; no fallback to the battle sprite)
        var sprite = data.Character.RewardCardPortrait;
        if (sprite == null && warnedMissingPortrait.Add(data.Character))
            Debug.LogWarning($"[PartyPanel] {data.Character.CharacterName} has no RewardCardPortrait assigned.");
        card.Portrait.sprite = sprite;
        card.Portrait.color = data.Dead ? FallenPortraitColor : (sprite != null ? Color.white : CardColor);
        BuildOrderBadge(card, order + 1);

        card.StripText.text = data.PortraitText;
        card.StripText.color = data.Dead ? DeadTextColor : TextColor;
        card.Header.text = data.Header;
        card.Elements.text = data.Elements;
        card.Modifiers.text = data.Modifiers;
        TooltipTarget.Attach(card.Elements.gameObject, () => ReelTip("Element Weights", data.ElementTable));
        TooltipTarget.Attach(card.Modifiers.gameObject, () => ReelTip("Modifier Weights", data.ModifierTable));

        foreach (var pair in data.Items)
            Instantiate(ItemCellPrefab, card.ItemsGrid).Setup(pair.Key, pair.Value, UITheme.Instance.GetRarityColor(pair.Key.Rarity));
    }

    // Attack order number in the portrait's top-right corner, built in code and styled by the fields above
    private void BuildOrderBadge(PartyCardView card, int number)
    {
        var rt = RuntimeUI.CreatePanel(card.Portrait.transform, "OrderBadge", BadgeColor);
        RuntimeUI.Anchor(rt, Vector2.one, new Vector2(-BadgeInset, -BadgeInset), new Vector2(BadgeSize, BadgeSize));
        var label = RuntimeUI.CreateText(rt, number.ToString(), BadgeFontSize, TextAlignmentOptions.Center, BadgeTextColor);
        RuntimeUI.Stretch(label.rectTransform);
        TooltipTarget.Attach(rt.gameObject, () => new TooltipData { Title = $"Attack Order: {number}" });
    }

    // Sits directly under the gold counter; stays at its saved position if there isn't one
    private void PlaceButton()
    {
        if (gold == null) gold = FindFirstObjectByType<GoldDisplayUI>();
        RectTransform target = null;
        if (gold != null)
            target = gold.GetComponent<RectTransform>() ?? (gold.GoldText != null ? gold.GoldText.rectTransform : null);
        if (target == null) return;

        var corners = new Vector3[4];
        target.GetWorldCorners(corners); // 0 = bottom-left
        var targetCanvas = target.GetComponentInParent<Canvas>();
        Camera cam = targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? targetCanvas.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);

        var canvasRt = (RectTransform)buttonCanvas.transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, null, out var local)) return;
        var rect = canvasRt.rect;
        ButtonRect.anchoredPosition = new Vector2(local.x - rect.xMin, local.y - rect.yMax - ButtonGap);
    }
}
