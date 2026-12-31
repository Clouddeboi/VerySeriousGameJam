using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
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
        PanelRoot.SetActive(true);
        Refresh(true);
    }

    private void Close() => PanelRoot.SetActive(false);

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

    private void BuildCard(CardData data, float height)
    {
        var card = Instantiate(CardPrefab, CardList);
        card.name = data.Character.CharacterName + "Card";
        card.Layout.preferredHeight = height;
        card.Background.color = data.Dead ? DeadCardColor : CardColor;

        // Portrait (reuses the reward card portrait; no fallback to the battle sprite)
        var sprite = data.Character.RewardCardPortrait;
        if (sprite == null && warnedMissingPortrait.Add(data.Character))
            Debug.LogWarning($"[PartyPanel] {data.Character.CharacterName} has no RewardCardPortrait assigned.");
        card.Portrait.sprite = sprite;
        card.Portrait.color = data.Dead ? FallenPortraitColor : (sprite != null ? Color.white : CardColor);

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
