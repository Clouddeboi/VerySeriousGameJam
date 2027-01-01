using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Journal opened with the J key (UITheme.JournalKey). Instantiated from Resources/UI/Journal, pauses the game while open.
// Discovery state lives in Journal; the lists come from Resources/JournalCatalog.
public class JournalUI : MonoBehaviour
{
    private enum Tab { Jackpots, Rooms, Elements, Modifiers, Items, Buffs, Debuffs, Characters }

    public static bool IsOpen { get; private set; }
    private static UITheme Theme => UITheme.Instance;

    [Header("Scene references")]
    public GameObject Root;
    public RectTransform Content;
    public ScrollRect Scroll;
    public GridLayoutGroup Grid;
    [Tooltip("In tab order: Jackpots, Rooms, Elements, Modifiers, Items, Buffs, Debuffs, Characters")]
    public Button[] TabButtons;
    public Button CloseButton;

    [Header("Look")]
    public Color TabColor = Color.gray;
    public Color TabActiveColor = Color.white;
    public Color CardColor = Color.gray;
    public Color CardLockedColor = Color.black;
    public Color CardLockedTextColor = Color.gray;
    public Sprite CardSprite;
    public string UnknownText = "???";
    public Vector2 CardSize = new Vector2(420f, 360f);
    public Vector2 CharacterCardSize = new Vector2(300f, 380f);

    private RectTransform content => Content;
    private readonly List<Image> tabImages = new List<Image>();
    private Tab current;
    private float previousScale = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<JournalUI>() != null) return;
        var prefab = Resources.Load<JournalUI>("UI/Journal");
        if (prefab == null) { Debug.LogError("[Journal] Prefab missing. Run Tools > UI > Journal > Build."); return; }
        var instance = Instantiate(prefab);
        instance.name = "JournalUI";
        DontDestroyOnLoad(instance.gameObject);
    }

    private void Awake()
    {
        Root.SetActive(false);
        for (int i = 0; i < TabButtons.Length; i++)
        {
            var tab = (Tab)i;
            TabButtons[i].onClick.AddListener(() => Select(tab, false));
            tabImages.Add(TabButtons[i].GetComponent<Image>());
        }
        CloseButton.onClick.AddListener(Close);
    }

    private void Update()
    {
        if (Input.GetKeyDown(Theme.JournalKey)) { if (IsOpen) Close(); else Open(); }
    }

    // Runs after every Update, so other Esc handlers see IsOpen and ignore the key that closes the journal
    private void LateUpdate()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    private void OnDestroy() { if (IsOpen) Close(); }

    private void Open()
    {
        Root.SetActive(true);
        previousScale = Time.timeScale;
        Time.timeScale = 0f;
        IsOpen = true;
        Journal.OnChanged += Refresh;
        Select(current, false);
    }

    private void Close()
    {
        Journal.OnChanged -= Refresh;
        IsOpen = false;
        Time.timeScale = previousScale;
        if (Root != null) Root.SetActive(false);
    }

    private void Refresh() => Select(current, true);

    // ---------- Frame ----------
    // The frame is a prefab (Tools > UI > Journal > Build); cards below are filled from game data.

    private void Select(Tab tab, bool keepScroll)
    {
        float scrollPos = Scroll.verticalNormalizedPosition;
        current = tab;
        for (int i = 0; i < tabImages.Count; i++)
            tabImages[i].color = i == (int)tab ? TabActiveColor : TabColor;

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            var child = content.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        Grid.cellSize = tab == Tab.Characters ? CharacterCardSize : CardSize;

        var catalog = JournalCatalog.Instance;
        switch (tab)
        {
            case Tab.Jackpots:
                if (catalog?.Synergies != null) foreach (var s in catalog.Synergies) if (s != null) JackpotCard(s);
                break;
            case Tab.Rooms:
                if (catalog?.Rooms != null) foreach (var r in catalog.Rooms) RoomCard(r);
                break;
            case Tab.Elements:
                if (catalog?.Elements != null) foreach (var e in catalog.Elements) if (e.Symbol != null) ElementCard(e);
                break;
            case Tab.Modifiers:
                if (catalog?.Modifiers != null) foreach (var m in catalog.Modifiers) if (m.Symbol != null) ModifierCard(m);
                break;
            case Tab.Items:
                if (catalog?.Items != null) foreach (var it in catalog.Items) if (it != null) ItemCard(it);
                break;
            case Tab.Buffs:
            case Tab.Debuffs:
                var wanted = tab == Tab.Buffs ? EffectCategory.Buff : EffectCategory.Debuff;
                if (catalog?.Effects != null)
                    foreach (var fx in catalog.Effects)
                        if (fx != null && fx.Category == wanted) EffectCard(fx, catalog.Effects);
                break;
            case Tab.Characters:
                var roster = CharacterRoster.Instance;
                if (roster?.Characters != null) foreach (var c in roster.Characters) if (c != null) CharacterCard(c);
                break;
        }

        Canvas.ForceUpdateCanvases();
        Scroll.verticalNormalizedPosition = keepScroll ? scrollPos : 1f;
    }

    // ---------- Cards ----------

    private void JackpotCard(WeaponSynergy s)
    {
        bool known = Journal.HasSynergy(s);
        var card = NewCard(s.name, known);
        if (!known) { Unknown(card); return; }

        Column(card);
        Line(card, s.SynergyName, 32f, TextAlignmentOptions.TopLeft, 44f);

        var row = new GameObject("Recipe", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.transform.SetParent(card, false);
        row.GetComponent<LayoutElement>().preferredHeight = 90f;
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 12f;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        bool first = true;
        void Part(Sprite icon, string label)
        {
            if (!first) Inline(row.transform, null, "+", 44f, 30f);
            first = false;
            Inline(row.transform, icon, label, 80f, 120f);
        }
        if (s.RequiredWeapon != null) Part(s.RequiredWeapon.Icon, s.RequiredWeapon.DisplayName);
        if (s.RequiredElement != null) Part(s.RequiredElement.Icon, s.RequiredElement.DisplayName);
        if (s.RequiredModifier != null) Part(s.RequiredModifier.Icon, s.RequiredModifier.DisplayName);
        Body(card, Describe(s));
    }

    private void RoomCard(JournalCatalog.RoomEntry r)
    {
        bool known = Journal.HasRoom(r.Type);
        var card = NewCard(r.Type.ToString(), known);
        if (!known) { Unknown(card); return; }

        Column(card);
        Line(card, Regex.Replace(r.Type.ToString(), "(?<!^)([A-Z])", " $1"), 30f, TextAlignmentOptions.TopLeft, 40f);
        Icon(card, r.Icon != null ? r.Icon : MapIcon(r.Type), 90f);
        Body(card, r.Description);
    }

    private void ElementCard(JournalCatalog.ElementEntry e)
    {
        var sym = e.Symbol;
        bool known = Journal.HasElement(sym.Type);
        var card = NewCard(sym.name, known);
        if (!known) { Unknown(card); return; }

        Column(card);
        Line(card, sym.DisplayName, 30f, TextAlignmentOptions.TopLeft, 40f);
        Icon(card, sym.Icon, 70f);
        var lines = new List<string>();
        if (sym.AppliedEffect != null)
            lines.Add($"{(sym.AppliesEffectToAttacker ? "Applies to the attacker" : "Applies")} {sym.AppliedEffect.DisplayName}: {sym.AppliedEffectChance * 100f:0.#}% chance");
        if (sym.BoostedWeapon != null && sym.BoostedWeaponDamageMultiplier != 1f)
            lines.Add($"{sym.BoostedWeapon.DisplayName} damage x{sym.BoostedWeaponDamageMultiplier:0.##}");
        Body(card, e.Description + Extra(lines));
    }

    private void ModifierCard(JournalCatalog.ModifierEntry m)
    {
        var sym = m.Symbol;
        bool known = Journal.HasModifier(sym);
        var card = NewCard(sym.name, known);
        if (!known) { Unknown(card); return; }

        Column(card);
        Line(card, sym.DisplayName, 30f, TextAlignmentOptions.TopLeft, 40f);
        Icon(card, sym.Icon, 70f);
        Body(card, m.Description);
    }

    private void ItemCard(UniqueItemSO item)
    {
        bool known = Journal.HasItem(item);
        var card = NewCard(item.name, known);
        if (!known) { Unknown(card); return; }

        Column(card);
        Line(card, item.ItemName, 28f, TextAlignmentOptions.TopLeft, 38f, Theme.GetRarityColor(item.Rarity));
        Icon(card, item.Icon, 70f);
        string text = string.IsNullOrEmpty(item.Description) ? item.EffectDescription : item.Description + "\n" + item.EffectDescription;
        if (!string.IsNullOrEmpty(item.ConditionText)) text += "\n" + item.ConditionText;
        Body(card, text);
        Line(card, $"{item.Rarity} - {(item.MaxStack > 0 ? "max " + item.MaxStack + " per character" : "unlimited")}",
            20f, TextAlignmentOptions.TopLeft, 28f, Theme.TooltipValuesColor);
    }

    private void EffectCard(EffectDataSO fx, EffectDataSO[] all)
    {
        bool known = Journal.HasEffect(fx);
        var card = NewCard(fx.name, known);
        if (!known) { Unknown(card); return; }

        Column(card);
        Line(card, fx.DisplayName, 30f, TextAlignmentOptions.TopLeft, 40f);
        Icon(card, fx.Icon, 60f);
        var lines = new List<string>();
        foreach (var other in all)
            if (other != null && other != fx && Journal.HasInteraction(fx, other))
                AddInteractions(fx, other, lines);
        foreach (var el in catalog_Elements())
            if (Journal.HasElementOnEffect(el.Symbol.Type, fx))
                lines.Add($"Reacts to {el.Symbol.DisplayName}");
        Body(card, EffectTooltip.Build(new ActiveEffect { Data = fx, RemainingTurns = fx.DurationTurns, StackCount = 1 }).Description + Extra(lines));
    }

    // Extra info lines appended to a card's body text so everything shrinks to fit together
    private static string Extra(List<string> lines) =>
        lines.Count == 0 ? "" : $"\n<color=#{ColorUtility.ToHtmlStringRGB(Theme.TooltipValuesColor)}>{string.Join("\n", lines)}</color>";

    private static string Describe(WeaponSynergy s)
    {
        var parts = new List<string>();
        if (s.Effects != null)
            foreach (var fx in s.Effects)
            {
                if (fx == null) continue;
                string text = DescribeEffect(fx);
                if (!string.IsNullOrEmpty(text)) parts.Add(text);
            }
        return string.Join(". ", parts) + (parts.Count > 0 ? "." : "");
    }

    private static string DescribeEffect(SynergyEffect fx)
    {
        string fxName = fx.EffectData != null ? fx.EffectData.DisplayName : "an effect";
        string who = fx.AffectsAllEnemies ? "all enemies" : "the target";
        switch (fx.Type)
        {
            case SynergyEffectType.FlatDamageBonus: return $"Deals +{fx.FlatDamageBonus} damage";
            case SynergyEffectType.PercentDamageBonus: return $"Deals {fx.PercentDamageBonus * 100f:0.#}% more damage";
            case SynergyEffectType.AdditionalHits: return $"Hits {fx.AdditionalHits} extra time(s)";
            case SynergyEffectType.ApplyEffectToTarget: return $"Applies {fxName} to {who}";
            case SynergyEffectType.ApplyEffectToSelf: return $"Applies {fxName} to the attacker";
            case SynergyEffectType.RemoveEffectFromTarget: return $"Removes {fxName} from {who}";
            case SynergyEffectType.RemoveEffectFromSelf: return $"Removes {fxName} from the attacker";
            case SynergyEffectType.HealSelf: return $"Heals the attacker for {fx.HealAmount}";
            case SynergyEffectType.HealTarget: return $"Heals the target for {fx.HealAmount}";
            case SynergyEffectType.HealSelfPercent: return $"Heals the attacker for {fx.PercentMaxHP * 100f:0.#}% max HP";
            case SynergyEffectType.DamageSelfPercent: return $"Costs the attacker {fx.PercentMaxHP * 100f:0.#}% max HP";
            case SynergyEffectType.GrantModifier: return fx.ModifierData != null ? $"Also counts as a {fx.ModifierData.DisplayName} roll" : "Grants a bonus modifier";
            case SynergyEffectType.ReplaceElementEffect: return $"The element applies {fxName} instead";
            case SynergyEffectType.ExtraElementStacks: return $"Element effect applies {fx.Stacks} times per hit";
            case SynergyEffectType.ElementChanceBonus: return $"+{fx.Amount * 100f:0.#}% element effect chance";
            case SynergyEffectType.LifestealBonus: return $"Heals for {fx.Amount * 100f:0.#}% of damage dealt";
            case SynergyEffectType.RemoveBuffsFromTarget: return "Strips all buffs from the target";
            case SynergyEffectType.ApplyEffectToRandomEnemy: return $"Applies {fxName} to a random enemy";
            default: return fx.Description;
        }
    }

    private static IEnumerable<JournalCatalog.ElementEntry> catalog_Elements()
    {
        var list = JournalCatalog.Instance?.Elements;
        if (list == null) yield break;
        foreach (var e in list) if (e.Symbol != null) yield return e;
    }

    private static void AddInteractions(EffectDataSO fx, EffectDataSO other, List<string> lines)
    {
        string name = other.DisplayName;
        if (fx.Interactions != null)
            foreach (var r in fx.Interactions)
                if (r.TargetEffect == other)
                    lines.Add(r.InteractionType == EffectInteractionType.RemoveCompletely ? $"Removes {name}" : $"Weakens {name}");
        if (other.Interactions != null)
            foreach (var r in other.Interactions)
                if (r.TargetEffect == fx)
                    lines.Add(r.InteractionType == EffectInteractionType.RemoveCompletely ? $"Removed by {name}" : $"Weakened by {name}");
        if (fx.BlockedByEffects != null && System.Array.IndexOf(fx.BlockedByEffects, other) >= 0)
            lines.Add(fx.ConsumesBlockingEffect ? $"Removes {name} instead of applying" : $"Blocked by {name}");
        if (other.BlockedByEffects != null && System.Array.IndexOf(other.BlockedByEffects, fx) >= 0)
            lines.Add(other.ConsumesBlockingEffect ? $"Removed by {name}" : $"Prevents {name}");
    }

    // Rooms without their own journal icon reuse the map node icons
    private static Sprite MapIcon(RoomType type)
    {
        var map = FindFirstObjectByType<MapUI>(FindObjectsInactive.Include);
        if (map == null) return null;
        switch (type)
        {
            case RoomType.Combat: return map.CombatIcon;
            case RoomType.Elite: return map.EliteIcon;
            case RoomType.Shop: return map.ShopIcon;
            case RoomType.Boss: return map.BossIcon;
            case RoomType.MiniBoss: return map.MidBossIcon != null ? map.MidBossIcon : map.BossIcon;
            case RoomType.Recruitment: return map.RecruitmentIcon != null ? map.RecruitmentIcon : map.ShopIcon;
            case RoomType.Sacrifice: return map.SacrificeIcon != null ? map.SacrificeIcon : map.EliteIcon;
            case RoomType.Blessing: return map.BlessingIcon != null ? map.BlessingIcon : map.ShopIcon;
            case RoomType.BlackMarket: return map.BlackMarketIcon != null ? map.BlackMarketIcon : map.ShopIcon;
            default: return null;
        }
    }

    private void CharacterCard(Character c)
    {
        bool known = Journal.HasCharacter(c);
        var card = NewCard(c.name, known);
        if (!known) { Unknown(card); return; }

        Column(card);
        Icon(card, c.Portrait, 170f);
        Line(card, c.CharacterName, 26f, TextAlignmentOptions.Center, 34f);
        Line(card, c.Role != null ? c.Role.RoleName : "", 20f, TextAlignmentOptions.Center, 26f, Theme.TooltipConditionColor);
        Line(card, $"Weapon: {(c.WeaponLock != null ? c.WeaponLock.DisplayName : "Random")}", 18f, TextAlignmentOptions.Center, 24f);
        Line(card, $"HP {c.MaxHP}", 18f, TextAlignmentOptions.Center, 24f, Theme.TooltipValuesColor);
    }

    // ---------- Building blocks ----------

    private RectTransform NewCard(string name, bool known) =>
        RuntimeUI.CreatePanel(content, name, known ? CardColor : CardLockedColor, CardSprite);

    private void Unknown(RectTransform card)
    {
        var t = RuntimeUI.CreateText(card, UnknownText, 56f, TextAlignmentOptions.Center, CardLockedTextColor);
        RuntimeUI.Stretch(t.rectTransform);
    }

    private static void Column(RectTransform card)
    {
        var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(16, 16, 12, 12);
        v.spacing = 6f;
        v.childAlignment = TextAnchor.UpperLeft;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
    }

    private static TMP_Text Line(Transform parent, string text, float size, TextAlignmentOptions align, float height, Color? color = null)
    {
        var t = RuntimeUI.CreateText(parent, text, size, align, color);
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = Mathf.Max(8f, size * 0.4f);
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        return t;
    }

    // Description text takes the remaining space and shrinks to fit
    private static void Body(Transform parent, string text)
    {
        var t = RuntimeUI.CreateText(parent, text ?? "", 22f, TextAlignmentOptions.TopLeft);
        t.enableAutoSizing = true;
        t.fontSizeMin = 8f;
        t.fontSizeMax = 22f;
        t.overflowMode = TextOverflowModes.Ellipsis;
        var le = t.gameObject.AddComponent<LayoutElement>();
        le.flexibleHeight = 1f;
        le.minHeight = 30f;
    }

    private static void Icon(Transform parent, Sprite sprite, float height)
    {
        if (sprite == null) return;
        var go = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        go.GetComponent<LayoutElement>().preferredHeight = height;
    }

    // Icon with a text fallback, used in the jackpot recipe row
    private static void Inline(Transform parent, Sprite sprite, string label, float iconSize, float textWidth)
    {
        if (sprite != null)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = iconSize;
            return;
        }

        var t = RuntimeUI.CreateText(parent, label, 24f, TextAlignmentOptions.Center);
        t.gameObject.AddComponent<LayoutElement>().preferredWidth = textWidth;
    }
}
